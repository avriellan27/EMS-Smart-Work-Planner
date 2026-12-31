using EMServices.Api.Services.Today;

namespace EMServices.Api.Services.Buddy;

// Data is kept in memory until the shared task table exists.
public sealed class BuddyService
{
    // TODO(Faith): take the officer and buddy pairing from login
    private const string First = "Ashton";
    private const string Second = "Weile";

    private static readonly TimeSpan ReplyTime = TimeSpan.FromMinutes(2);

    private readonly object _lock = new();
    private readonly TimeProvider _time;
    private readonly List<BuddyTask> _tasks = [];
    private readonly List<BuddyRequest> _requests = [];
    private readonly List<HistoryDto> _history = [];
    private int _nextRequestId = 1;

    public BuddyService(TimeProvider time)
    {
        _time = time;
        Reset();
    }

    public BuddyBoard GetBoard(string? officer)
    {
        lock (_lock)
        {
            ReturnExpired();
            var me = officer == Second ? Second : First;
            var buddy = BuddyOf(me);
            var today = Today();

            return new BuddyBoard(
                me,
                buddy,
                Tasks(t => t.Owner == me && t.Status == PlanTaskStatus.Open),
                Tasks(t => t.Owner == buddy && t.ScheduledDate == today)
                    .OrderBy(t => Enum.Parse<TaskCategory>(t.Category)).ToArray(),
                _tasks.Count(t => t.Owner == buddy),
                Requests(r => r.To == me),
                Requests(r => r.From == me),
                _history.AsEnumerable().Reverse().ToArray());
        }
    }

    // Each action returns an error message, or null if it worked.
    public string? SendTask(string officer, int? taskId, string? note)
    {
        lock (_lock)
        {
            ReturnExpired();
            var error = Check(officer, note);
            if (error is not null) return error;
            if (taskId is null) return "Choose a task to give to your buddy.";

            var task = _tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null || task.Owner != officer || task.Status != PlanTaskStatus.Open)
                return "That task is not available to give.";

            Request(task, officer, note);
            return null;
        }
    }

    public string? SendDay(string officer, string? note)
    {
        lock (_lock)
        {
            ReturnExpired();
            var error = Check(officer, note);
            if (error is not null) return error;

            var today = Today();
            var tasks = _tasks
                .Where(t => t.Owner == officer && t.Status == PlanTaskStatus.Open && t.ScheduledDate == today)
                .ToList();
            if (tasks.Count == 0) return "You have no open tasks today.";

            foreach (var task in tasks) Request(task, officer, note);
            return null;
        }
    }

    public string? Respond(string officer, int requestId, bool accept)
    {
        lock (_lock)
        {
            ReturnExpired();
            var request = _requests.FirstOrDefault(r => r.Id == requestId && r.To == officer);
            if (request is null) return "This request is no longer waiting.";

            Close(request, accept ? "Accepted" : "Declined");
            return null;
        }
    }

    // Demo button: ends the 2 minute wait straight away.
    public string? Timeout(string officer, int requestId)
    {
        lock (_lock)
        {
            ReturnExpired();
            var request = _requests.FirstOrDefault(r => r.Id == requestId && r.From == officer);
            if (request is null) return "This request is no longer waiting.";

            Close(request, "Returned (no response)");
            return null;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _tasks.Clear();
            _requests.Clear();
            _history.Clear();
            Seed();
        }
    }

    private static string BuddyOf(string officer) => officer == First ? Second : First;

    private static string? Check(string officer, string? note)
    {
        if (officer is not (First or Second)) return "Unknown officer.";
        return note?.Trim().Length > 200 ? "Keep the note to 200 characters or fewer." : null;
    }

    private void Request(BuddyTask task, string from, string? note)
    {
        task.Status = PlanTaskStatus.PendingTakeover;
        _requests.Add(new BuddyRequest(
            _nextRequestId++, task.Id, from, BuddyOf(from), note?.Trim() ?? "", _time.GetUtcNow() + ReplyTime));
    }

    private void Close(BuddyRequest request, string result)
    {
        var task = _tasks.Single(t => t.Id == request.TaskId);
        task.Status = PlanTaskStatus.Open;
        if (result == "Accepted") task.Owner = request.To;

        _requests.Remove(request);
        _history.Add(new HistoryDto(_time.GetUtcNow(), task.Title, request.From, request.To, result));
    }

    private void ReturnExpired()
    {
        foreach (var request in _requests.Where(r => r.ExpiresAt <= _time.GetUtcNow()).ToList())
            Close(request, "Returned (no response)");
    }

    private DateOnly Today() =>
        DateOnly.FromDateTime(_time.GetUtcNow().ToOffset(TimeSpan.FromHours(8)).DateTime);

    private BuddyTaskDto[] Tasks(Func<BuddyTask, bool> filter) =>
        _tasks.Where(filter)
            .Select(t => new BuddyTaskDto(t.Id, t.Title, t.Block, t.Category.ToString()))
            .ToArray();

    private BuddyRequestDto[] Requests(Func<BuddyRequest, bool> filter) =>
        _requests.Where(filter)
            .Select(r =>
            {
                var task = _tasks.Single(t => t.Id == r.TaskId);
                var seconds = (int)Math.Ceiling((r.ExpiresAt - _time.GetUtcNow()).TotalSeconds);
                return new BuddyRequestDto(r.Id, task.Title, task.Block, r.From, r.To, r.Note, seconds);
            })
            .ToArray();

    private void Seed()
    {
        var today = Today();

        void Add(string owner, int daysAhead, TaskCategory category, string title, string block) =>
            _tasks.Add(new BuddyTask
            {
                Id = _tasks.Count + 1, Owner = owner, ScheduledDate = today.AddDays(daysAhead),
                Category = category, Title = title, Block = block
            });

        const TaskCategory safety = TaskCategory.Safety;
        const TaskCategory urgent = TaskCategory.ResidentUrgent;
        const TaskCategory upkeep = TaskCategory.Maintenance;

        Add(First, 0, safety, "Inspect loose handrail", "Blk 214, Level 8");
        Add(First, 0, urgent, "Water seepage follow-up", "Blk 208, #04-118");
        Add(First, 0, safety, "Check fire hose cabinet", "Blk 203, Level 5");
        Add(First, 0, urgent, "Lift feedback follow-up", "Blk 205, Lift A");
        Add(First, 1, upkeep, "Inspect roof drainage", "Blk 201, Rooftop");
        Add(First, 1, safety, "Inspect emergency lighting", "Blk 214, Stairwell B");
        Add(First, 1, safety, "Resolve corridor obstruction", "Blk 212, Level 9");
        Add(First, 2, upkeep, "Service bin centre door", "Blk 218, Bin Centre");
        Add(First, 2, upkeep, "Inspect playground surfacing", "Sunview Playground");
        Add(First, 2, urgent, "Meet resident on seepage", "Blk 208, #04-118");
        Add(First, 3, upkeep, "Test staircase lighting", "Blk 216, Staircase A");
        Add(First, 3, urgent, "Review noisy pipe report", "Blk 210, #07-144");
        Add(First, 3, upkeep, "Touch up lobby wall", "Blk 210, Main Lobby");
        Add(First, 4, safety, "Secure electrical riser", "Blk 220, Level 3");
        Add(First, 4, upkeep, "Check water pressure", "Blk 209, Level 12");
        Add(First, 4, upkeep, "Inspect covered walkway", "Linkway 211-213");
        Add(First, 5, upkeep, "Replace noticeboard panel", "Blk 213, Lift Lobby");
        Add(First, 5, safety, "Check guardrail anchors", "Blk 225, Level 10");
        Add(First, 5, urgent, "Investigate ceiling stain", "Blk 223, #06-102");

        Add(Second, 1, safety, "Check exit signage", "Blk 301, Level 2");
        Add(Second, 1, urgent, "Choked floor trap", "Blk 303, #03-21");
        Add(Second, 2, upkeep, "Repaint kerb markings", "Blk 305, Car Park");
        Add(Second, 2, upkeep, "Service water pump", "Blk 302, Pump Room");
        Add(Second, 3, urgent, "Faulty letterbox lock", "Blk 304, Void Deck");
        Add(Second, 3, safety, "Inspect fire door", "Blk 306, Level 7");
        Add(Second, 4, upkeep, "Trim overgrown shrubs", "Blk 301, Garden");
        Add(Second, 4, upkeep, "Check rubbish chute", "Blk 303, Level 1");
    }
}

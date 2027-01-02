using EMServices.Api.Services.Today;

namespace EMServices.Api.Services.Buddy;

// Data is kept in memory until the shared task table exists.
public sealed class BuddyService
{
    private const string NoBuddy = "No buddy assigned to you yet.";
    private const string LongNote = "Keep the note to 200 characters or fewer.";

    private static readonly TimeSpan ReplyTime = TimeSpan.FromMinutes(2);

    private readonly object _lock = new();
    private readonly TimeProvider _time;
    private readonly List<BuddyTask> _tasks = [];
    private readonly List<BuddyRequest> _requests = [];
    private readonly List<HistoryDto> _history = [];
    private readonly HashSet<(string Officer, DateOnly Date)> _loaded = [];
    private readonly List<(string Officer, string Action)> _unsaved = [];
    private int _nextRequestId = 1;

    public BuddyService(TimeProvider time) => _time = time;

    // Gives an officer the tasks from their Today plan. Runs once per officer per day.
    public void AddTodayPlan(string officer, IReadOnlyList<PlanTask> plan)
    {
        lock (_lock)
        {
            var today = Today();
            if (!_loaded.Add((officer, today))) return;

            // Same tasks and order as the Today page
            var tasks = plan
                .Where(t => t.Status is not PlanTaskStatus.Completed and not PlanTaskStatus.PendingTakeover)
                .Where(t => t.ScheduledDate <= today)
                .OrderBy(t => t.Category)
                .ThenBy(t => t.DueDate)
                .ThenBy(t => t.Priority)
                .ThenBy(t => t.Id);

            foreach (var task in tasks)
            {
                _tasks.Add(new BuddyTask
                {
                    Id = _tasks.Count + 1,
                    Title = task.Title,
                    Block = task.Block,
                    Category = task.Category,
                    ScheduledDate = today,
                    Owner = officer
                });
            }
        }
    }

    public BuddyBoard GetBoard(string officer, string? buddy)
    {
        lock (_lock)
        {
            ReturnExpired();
            var today = Today();

            return new BuddyBoard(
                officer,
                buddy,
                Tasks(t => t.Owner == officer && t.Status == PlanTaskStatus.Open && t.ScheduledDate == today),
                Tasks(t => t.Owner == buddy && t.ScheduledDate == today)
                    .OrderBy(t => Enum.Parse<TaskCategory>(t.Category)).ToArray(),
                _tasks.Count(t => t.Owner == buddy),
                Requests(r => r.To == officer && r.From == buddy),
                Requests(r => r.From == officer),
                _history.Where(h => h.From == officer || h.To == officer).Reverse().ToArray());
        }
    }

    // Each action returns an error message, or null if it worked.
    public string? SendTask(string officer, string? buddy, int? taskId, string? note)
    {
        lock (_lock)
        {
            ReturnExpired();
            if (buddy is null) return NoBuddy;
            if (IsTooLong(note)) return LongNote;
            if (taskId is null) return "Choose a task to give to your buddy.";

            var task = _tasks.FirstOrDefault(t => t.Id == taskId);
            if (task is null || task.Owner != officer || task.Status != PlanTaskStatus.Open)
                return "That task is not available to give.";

            Request(task, officer, buddy, note);
            return null;
        }
    }

    public string? SendDay(string officer, string? buddy, string? note)
    {
        lock (_lock)
        {
            ReturnExpired();
            if (buddy is null) return NoBuddy;
            if (IsTooLong(note)) return LongNote;

            var today = Today();
            var tasks = _tasks
                .Where(t => t.Owner == officer && t.Status == PlanTaskStatus.Open && t.ScheduledDate == today)
                .ToList();
            if (tasks.Count == 0) return "You have no open tasks today.";

            foreach (var task in tasks) Request(task, officer, buddy, note);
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

    // Handover events not yet written to the database
    public IReadOnlyList<(string Officer, string Action)> TakeLogEntries()
    {
        lock (_lock)
        {
            var entries = _unsaved.ToArray();
            _unsaved.Clear();
            return entries;
        }
    }

    private static bool IsTooLong(string? note) => note?.Trim().Length > 200;

    private void Request(BuddyTask task, string from, string to, string? note)
    {
        task.Status = PlanTaskStatus.PendingTakeover;
        _unsaved.Add((from, $"Buddy handover: asked {to} to take '{task.Title}'"));
        _requests.Add(new BuddyRequest(
            _nextRequestId++, task.Id, from, to, note?.Trim() ?? "", _time.GetUtcNow() + ReplyTime));
    }

    private void Close(BuddyRequest request, string result)
    {
        var task = _tasks.Single(t => t.Id == request.TaskId);
        task.Status = PlanTaskStatus.Open;
        if (result == "Accepted") task.Owner = request.To;

        _requests.Remove(request);
        _unsaved.Add((request.From, $"Buddy handover of '{task.Title}' to {request.To}: {result}"));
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
}

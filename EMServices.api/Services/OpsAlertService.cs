using EMServices.Api.Dtos;
using EMServices.Api.Models;
using EMServices.Api.Models.Entities;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

public sealed class OpsAlertService(
    IOpsAlertStore store,
    ITodaySampleTaskSource todayTaskSource,
    ITaskCreator taskCreator,
    IOfficerDirectory officerDirectory,
    ICurrentUser currentUser,
    IActivityLogger activityLogger,
    TimeProvider timeProvider) : IOpsAlertService
{
    private static readonly TimeZoneInfo SingaporeTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Singapore");
    private readonly SemaphoreSlim _conversionLock = new(1, 1);

    public Task<OpsAlertServiceResult<OpsAlertListResponse>> GetAlertsAsync(
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        if (skip < 0)
        {
            return Task.FromResult(OpsAlertServiceResult<OpsAlertListResponse>.Failure(
                400, "Skip must be zero or greater.", Error("skip", "Skip must be zero or greater.")));
        }

        if (take is < 1 or > 100)
        {
            return Task.FromResult(OpsAlertServiceResult<OpsAlertListResponse>.Failure(
                400, "Take must be between 1 and 100.", Error("take", "Take must be between 1 and 100.")));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var all = store.GetAll();
        var convertedCutoff = timeProvider.GetUtcNow().AddHours(-24);
        var orderedAlerts = all
            .Where(alert => alert.Status == OpsAlertStatus.New ||
                (alert.Status == OpsAlertStatus.Converted && alert.RaisedAt >= convertedCutoff))
            .OrderBy(alert => alert.Status == OpsAlertStatus.New ? 0 : 1)
            .ThenByDescending(alert => alert.IsSafety)
            .ThenBy(alert => alert.Priority)
            .ThenByDescending(alert => alert.RaisedAt)
            .ThenBy(alert => alert.Id)
            .ToArray();
        var page = orderedAlerts.Skip(skip).Take(take + 1).ToArray();
        var hasMore = page.Length > take;
        var selected = page.Take(take)
            .Select(alert => OpsAlertDto.FromAlert(alert, IsPossibleDuplicate(alert, all)))
            .ToArray();

        return Task.FromResult(OpsAlertServiceResult<OpsAlertListResponse>.Success(
            new OpsAlertListResponse(selected, skip, take, hasMore)));
    }

    public async Task<IReadOnlyList<OfficerBoardItemDto>> GetOfficerBoardAsync(CancellationToken cancellationToken = default)
    {
        var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
        var today = DateOnly.FromDateTime(now.DateTime);
        var tasks = await todayTaskSource.GetTasksAsync(today, cancellationToken);
        return officerDirectory.BuildBoard(tasks, today);
    }

    public async Task<OpsAlertServiceResult<ConvertAlertResponse>> ConvertAsync(
        int id,
        ConvertAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = ValidateRequest(request);
        if (errors.Count > 0)
        {
            return OpsAlertServiceResult<ConvertAlertResponse>.Failure(400, "The conversion request is invalid.", errors);
        }

        await _conversionLock.WaitAsync(cancellationToken);
        try
        {
            var alert = store.Find(id);
            if (alert is null)
            {
                return OpsAlertServiceResult<ConvertAlertResponse>.Failure(404, "Ops alert was not found.");
            }

            if (alert.Status == OpsAlertStatus.Converted)
            {
                return OpsAlertServiceResult<ConvertAlertResponse>.Failure(409, "This alert has already been converted.");
            }

            if (alert.Status != OpsAlertStatus.New)
            {
                return OpsAlertServiceResult<ConvertAlertResponse>.Failure(409, "Only new alerts can be converted.");
            }

            var assigneeId = string.Equals(currentUser.Role, "Supervisor", StringComparison.OrdinalIgnoreCase)
                ? request.AssigneeId ?? currentUser.Name
                : currentUser.Name;
            var officer = officerDirectory.Find(assigneeId);
            if (officer is null)
            {
                return OpsAlertServiceResult<ConvertAlertResponse>.Failure(
                    400, "The selected officer is not available.", Error("assigneeId", "Select an available officer."));
            }

            if (officer.IsOnLeave && !request.ConfirmOnLeave)
            {
                var warningAlert = OpsAlertDto.FromAlert(alert, IsPossibleDuplicate(alert, store.GetAll()));
                return OpsAlertServiceResult<ConvertAlertResponse>.Success(
                    new ConvertAlertResponse(warningAlert, null, false, $"{officer.Name} is on leave. Confirm to assign this task anyway."));
            }

            var singaporeNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
            var category = GetTaskCategory(alert);
            var priority = alert.Priority == OpsAlertPriority.Critical
                ? TaskPriority.High
                : Enum.Parse<TaskPriority>(alert.Priority.ToString());
            var proposedTask = new PlanTask(
                0,
                alert.Title,
                alert.Block,
                category,
                priority,
                request.DueDate!.Value,
                DateOnly.FromDateTime(singaporeNow.DateTime),
                request.EffortHours,
                PlanTaskStatus.Open);
            var task = await taskCreator.CreateAsync(proposedTask, cancellationToken);
            var converted = alert with { Status = OpsAlertStatus.Converted, TaskId = task.Id };
            store.Replace(converted);
            activityLogger.Write(currentUser.Name, "Converted Ops alert", alert.Id, task.Id);

            return OpsAlertServiceResult<ConvertAlertResponse>.Success(
                new ConvertAlertResponse(
                    OpsAlertDto.FromAlert(converted, IsPossibleDuplicate(converted, store.GetAll())),
                    task.Id,
                    true,
                    null));
        }
        finally
        {
            _conversionLock.Release();
        }
    }

    public OpsAlertServiceResult<OpsAlertDto> Dismiss(int id)
    {
        var alert = store.Find(id);
        if (alert is null)
        {
            return OpsAlertServiceResult<OpsAlertDto>.Failure(404, "Ops alert was not found.");
        }

        if (alert.Status != OpsAlertStatus.New)
        {
            return OpsAlertServiceResult<OpsAlertDto>.Failure(409, "Only new alerts can be dismissed.");
        }

        var dismissed = alert with { Status = OpsAlertStatus.Dismissed, DismissedAt = timeProvider.GetUtcNow() };
        store.Replace(dismissed);
        activityLogger.Write(currentUser.Name, "Dismissed Ops alert", alert.Id);
        return OpsAlertServiceResult<OpsAlertDto>.Success(OpsAlertDto.FromAlert(dismissed, false));
    }

    public OpsAlertServiceResult<OpsAlertDto> UndoDismiss(int id)
    {
        var alert = store.Find(id);
        if (alert is null)
        {
            return OpsAlertServiceResult<OpsAlertDto>.Failure(404, "Ops alert was not found.");
        }

        if (alert.Status != OpsAlertStatus.Dismissed)
        {
            return OpsAlertServiceResult<OpsAlertDto>.Failure(409, "Only dismissed alerts can be restored.");
        }

        var restored = alert with { Status = OpsAlertStatus.New, DismissedAt = null };
        store.Replace(restored);
        return OpsAlertServiceResult<OpsAlertDto>.Success(OpsAlertDto.FromAlert(restored, IsPossibleDuplicate(restored, store.GetAll())));
    }

    public OpsAlertDto CreateDemoAlert()
    {
        var now = timeProvider.GetUtcNow();
        var next = store.GetAll().Count % 3;
        var demos = new (string Title, string Block, string Level, OpsAlertPriority Priority, bool IsSafety)[]
        {
            ("Water seepage near lift lobby", "Blk 118 Level 3", "Plumbing", OpsAlertPriority.High, false),
            ("Emergency exit door obstructed", "Blk 250 Level 1", "Fire safety", OpsAlertPriority.Critical, true),
            ("Street lamp flickering", "Blk 406 Carpark", "Electrical", OpsAlertPriority.Medium, false)
        };
        var demo = demos[next];
        var alert = store.Add(new OpsAlert(0, demo.Title, demo.Block, demo.Level, demo.Priority, demo.IsSafety, "Ops Centre demo", now));
        return OpsAlertDto.FromAlert(alert, IsPossibleDuplicate(alert, store.GetAll()));
    }

    private IReadOnlyDictionary<string, string[]> ValidateRequest(ConvertAlertRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (request.DueDate is null)
        {
            errors["dueDate"] = ["Due date is required."];
        }
        else
        {
            var now = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), SingaporeTimeZone);
            var today = DateOnly.FromDateTime(now.DateTime);
            if (request.DueDate.Value < today)
            {
                errors["dueDate"] = ["Due date cannot be in the past."];
            }
        }

        if (!double.IsFinite(request.EffortHours) || request.EffortHours is < 0.25 or > 8)
        {
            errors["effortHours"] = ["Effort must be between 0.25 and 8 hours."];
        }

        return errors;
    }

    private static TaskCategory GetTaskCategory(OpsAlert alert) =>
        alert.IsSafety
            ? TaskCategory.Safety
            : alert.Priority is OpsAlertPriority.Critical or OpsAlertPriority.High
                ? TaskCategory.ResidentUrgent
                : TaskCategory.Maintenance;

    private static bool IsPossibleDuplicate(OpsAlert alert, IReadOnlyList<OpsAlert> all) =>
        all.Any(other =>
            other.Id != alert.Id &&
            string.Equals(other.Title.Trim(), alert.Title.Trim(), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(other.Block.Trim(), alert.Block.Trim(), StringComparison.OrdinalIgnoreCase) &&
            Math.Abs((other.RaisedAt - alert.RaisedAt).TotalHours) <= 24);

    private static IReadOnlyDictionary<string, string[]> Error(string field, string message) =>
        new Dictionary<string, string[]> { [field] = [message] };
}

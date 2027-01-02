using EMServices.Api.Services.Accounts;

namespace EMServices.Api.Services;

// Replaces the in-memory logger with the group's shared SQLite Activity Log.
public sealed class AccountActivityLogger(AccountService accounts) : IActivityLogger
{
    public void Write(string actor, string action, int alertId, int? taskId = null)
    {
        var taskPart = taskId.HasValue ? $"; taskId={taskId.Value}" : string.Empty;
        accounts.Log(actor, $"{action}; alertId={alertId}{taskPart}");
    }
}

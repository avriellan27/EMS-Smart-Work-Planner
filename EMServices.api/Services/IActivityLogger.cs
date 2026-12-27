namespace EMServices.Api.Services;

public interface IActivityLogger
{
    void Write(string actor, string action, int alertId, int? taskId = null);
}

using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

public interface ITaskCreator
{
    Task<PlanTask> CreateAsync(PlanTask task, CancellationToken cancellationToken = default);
}

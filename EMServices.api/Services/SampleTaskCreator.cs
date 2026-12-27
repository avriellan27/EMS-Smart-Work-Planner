using System.Collections.Concurrent;
using EMServices.Api.Services.Today;

namespace EMServices.Api.Services;

// Replaced by task creation in the real Today task source.
public sealed class SampleTaskCreator : ITaskCreator
{
    private readonly ConcurrentDictionary<int, PlanTask> _createdTasks = new();
    private int _nextId = 1000;

    public IReadOnlyList<PlanTask> GetCreatedTasks() => _createdTasks.Values.OrderBy(task => task.Id).ToArray();

    public Task<PlanTask> CreateAsync(PlanTask task, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var createdTask = task with { Id = Interlocked.Increment(ref _nextId) };
        _createdTasks[createdTask.Id] = createdTask;
        return Task.FromResult(createdTask);
    }
}

namespace TaskManagementApi.Repositories;

using System.Collections.Concurrent;
using TaskManagementApi.Models;

public class InMemoryTaskRepository : ITaskRepository
{
    private readonly ConcurrentDictionary<Guid, BaseTask> _tasks = new();
    
    public Task<IEnumerable<BaseTask>> GetAllTasksAsync()
    {
        return Task.FromResult(_tasks.Values.AsEnumerable());
    }
    
    public Task<BaseTask?> GetTaskByIdAsync(Guid id)
    {
        _tasks.TryGetValue(id, out var task);
        return Task.FromResult(task);
    }
    
    public Task<BaseTask> AddTaskAsync(BaseTask task)
    {
        _tasks.TryAdd(task.Id, task);
        return Task.FromResult(task);
    }
    
    public Task<bool> UpdateTaskAsync(BaseTask task)
    {
        if (_tasks.ContainsKey(task.Id))
        {
            _tasks[task.Id] = task;
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }
    
    public Task<bool> DeleteTaskAsync(Guid id)
    {
        return Task.FromResult(_tasks.TryRemove(id, out _));
    }
}

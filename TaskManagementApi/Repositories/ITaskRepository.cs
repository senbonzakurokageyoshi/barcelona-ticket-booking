namespace TaskManagementApi.Repositories;

using TaskManagementApi.Models;

public interface ITaskRepository
{
    Task<IEnumerable<BaseTask>> GetAllTasksAsync();
    Task<BaseTask?> GetTaskByIdAsync(Guid id);
    Task<BaseTask> AddTaskAsync(BaseTask task);
    Task<bool> UpdateTaskAsync(BaseTask task);
    Task<bool> DeleteTaskAsync(Guid id);
}

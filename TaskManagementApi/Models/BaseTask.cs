namespace TaskManagementApi.Models;

public abstract class BaseTask
{
    // Properties
    public Guid Id { get; init; }
    public required string Title { get; set; }
    public DateTime CreatedAt { get; init; }
    public bool IsCompleted { get; private set; }
    
    // Delegate and Event
    public delegate void TaskCompletedEventHandler(BaseTask task);
    public event TaskCompletedEventHandler? OnTaskCompleted;
    
    // Constructor
    protected BaseTask()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        IsCompleted = false;
    }
    
    // Methods
    public void CompleteTask()
    {
        if (!IsCompleted)
        {
            IsCompleted = true;
            OnTaskCompleted?.Invoke(this);
        }
    }
}

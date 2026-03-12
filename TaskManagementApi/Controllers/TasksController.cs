namespace TaskManagementApi.Controllers;

using Microsoft.AspNetCore.Mvc;
using TaskManagementApi.Models;
using TaskManagementApi.Repositories;

[ApiController]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly ITaskRepository _repository;
    private readonly ILogger<TasksController> _logger;
    
    public TasksController(ITaskRepository repository, ILogger<TasksController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BaseTask>>> GetAllTasks()
    {
        /// <summary>
        /// Retrieves all tasks from the repository
        /// </summary>
        /// <returns>A collection of all tasks</returns>
        /// <response code="200">Returns the list of tasks</response>
        var tasks = await _repository.GetAllTasksAsync();
        return Ok(tasks);
    }

    [HttpPost("bug")]
    public async Task<ActionResult<BugReportTask>> CreateBugReport([FromBody] CreateBugReportDto dto)
    {
        /// <summary>
        /// Creates a new bug report task
        /// </summary>
        /// <param name="dto">The bug report details</param>
        /// <returns>The created bug report task</returns>
        /// <response code="201">Returns the newly created bug report</response>
        /// <response code="400">If the request is invalid</response>
        var bug = new BugReportTask
        {
            Title = dto.Title,
            SeverityLevel = dto.SeverityLevel
        };
        
        await _repository.AddTaskAsync(bug);
        return CreatedAtAction(nameof(GetAllTasks), new { id = bug.Id }, bug);
    }

    [HttpPost("feature")]
    public async Task<ActionResult<FeatureRequestTask>> CreateFeatureRequest([FromBody] CreateFeatureRequestDto dto)
    {
        /// <summary>
        /// Creates a new feature request task
        /// </summary>
        /// <param name="dto">The feature request details</param>
        /// <returns>The created feature request task</returns>
        /// <response code="201">Returns the newly created feature request</response>
        /// <response code="400">If the request is invalid</response>
        var feature = new FeatureRequestTask
        {
            Title = dto.Title,
            EstimatedHours = dto.EstimatedHours
        };
        
        await _repository.AddTaskAsync(feature);
        return CreatedAtAction(nameof(GetAllTasks), new { id = feature.Id }, feature);
    }

    [HttpPut("{id}/complete")]
    public async Task<ActionResult> CompleteTask(Guid id)
    {
        /// <summary>
        /// Marks a task as completed
        /// </summary>
        /// <param name="id">The task ID</param>
        /// <returns>No content on success</returns>
        /// <response code="204">Task completed successfully</response>
        /// <response code="404">Task not found</response>
        var task = await _repository.GetTaskByIdAsync(id);
        
        if (task is null)
            return NotFound();
        
        task.CompleteTask();
        await _repository.UpdateTaskAsync(task);
        
        return NoContent();
    }
}

namespace TaskManagementApi.Services;

using TaskManagementApi.Models;

public static class TaskFilterService
{
    public record FilterResult(
        List<BugReportTask> HighSeverityBugs,
        decimal TotalEstimatedHours
    );
    
    public static FilterResult FilterTasks(IEnumerable<BaseTask> tasks)
    {
        var highSeverityBugs = tasks
            .OfType<BugReportTask>()
            .Where(bug => !bug.IsCompleted && bug.SeverityLevel == SeverityLevel.High)
            .OrderByDescending(bug => bug.CreatedAt)
            .ToList();
        
        var totalHours = tasks
            .OfType<FeatureRequestTask>()
            .Where(feature => !feature.IsCompleted)
            .Sum(feature => feature.EstimatedHours);
        
        return new FilterResult(highSeverityBugs, totalHours);
    }
}

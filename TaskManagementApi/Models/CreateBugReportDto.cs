namespace TaskManagementApi.Models;

using System.ComponentModel.DataAnnotations;

public record CreateBugReportDto(
    [Required, MinLength(1)] string Title,
    [EnumDataType(typeof(SeverityLevel))] SeverityLevel SeverityLevel
);

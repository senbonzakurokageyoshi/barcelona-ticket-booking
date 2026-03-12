namespace TaskManagementApi.Models;

using System.ComponentModel.DataAnnotations;

public record CreateFeatureRequestDto(
    [Required, MinLength(1)] string Title,
    [Range(0.1, double.MaxValue)] decimal EstimatedHours
);

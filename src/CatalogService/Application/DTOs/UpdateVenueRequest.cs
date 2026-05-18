namespace CatalogService.Application.DTOs;

/// <summary>Payload for updating an existing venue.</summary>
public class UpdateVenueRequest
{
    public string? Name { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public int? TotalCapacity { get; set; }
}

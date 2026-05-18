namespace CatalogService.Application.DTOs;

/// <summary>Payload for creating a new venue.</summary>
public class CreateVenueRequest
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
}

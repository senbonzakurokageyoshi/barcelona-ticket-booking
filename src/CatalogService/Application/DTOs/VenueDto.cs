namespace CatalogService.Application.DTOs;

/// <summary>Read model returned to API consumers for a venue.</summary>
public class VenueDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
}

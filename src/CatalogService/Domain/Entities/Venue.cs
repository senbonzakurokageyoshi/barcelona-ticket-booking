namespace CatalogService.Domain.Entities;

/// <summary>A physical or virtual location where events take place.</summary>
public class Venue
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int TotalCapacity { get; set; }
    public ICollection<Event> Events { get; set; } = new List<Event>();
}

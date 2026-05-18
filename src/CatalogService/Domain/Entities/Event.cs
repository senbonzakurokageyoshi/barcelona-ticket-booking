namespace CatalogService.Domain.Entities;

/// <summary>A ticketed occurrence (concert, sports match, show, etc.).</summary>
public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TicketPrice { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public bool IsSoldOut { get; set; }
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = null!;
}

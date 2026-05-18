namespace CatalogService.Application.DTOs;

/// <summary>Read model returned to API consumers for an event.</summary>
public class EventDto
{
    public Guid Id { get; set; }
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
    public string VenueName { get; set; } = string.Empty;
}

namespace CatalogService.Application.DTOs;

/// <summary>Payload for creating a new event.</summary>
public class CreateEventRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TicketPrice { get; set; }
    public int TotalSeats { get; set; }
    public Guid VenueId { get; set; }
}

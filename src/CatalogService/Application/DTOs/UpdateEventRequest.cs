namespace CatalogService.Application.DTOs;

/// <summary>Payload for updating an existing event.</summary>
public class UpdateEventRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public decimal? TicketPrice { get; set; }
    public int? TotalSeats { get; set; }
}

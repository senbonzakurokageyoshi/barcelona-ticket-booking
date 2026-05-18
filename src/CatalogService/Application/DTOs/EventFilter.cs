namespace CatalogService.Application.DTOs;

/// <summary>Query parameters for filtering the event list.</summary>
public class EventFilter
{
    public DateTime? StartDateFrom { get; set; }
    public DateTime? StartDateTo { get; set; }
    public Guid? VenueId { get; set; }
    public string? Category { get; set; }
    public int? MinAvailableSeats { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

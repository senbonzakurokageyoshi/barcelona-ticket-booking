namespace BookingService.Application.DTOs;

/// <summary>Payload for creating a new booking.</summary>
public class CreateBookingRequest
{
    public Guid EventId { get; set; }
    public string EventTitle { get; set; } = string.Empty;
    public decimal TicketPrice { get; set; }
    public int Quantity { get; set; }
}

namespace BookingService.Domain.Entities;

/// <summary>A ticket reservation made by a user for a specific event.</summary>
public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid EventId { get; set; }

    /// <summary>Denormalized snapshot of the event title at booking time.</summary>
    public string EventTitle { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

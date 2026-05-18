namespace BookingService.Domain.Entities;

/// <summary>Lifecycle states for a ticket booking.</summary>
public enum BookingStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Failed
}

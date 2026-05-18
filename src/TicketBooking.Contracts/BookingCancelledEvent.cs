namespace TicketBooking.Contracts;

/// <summary>Published by BookingService when a user cancels a booking.</summary>
public record BookingCancelledEvent(Guid BookingId, Guid EventId, int Quantity);

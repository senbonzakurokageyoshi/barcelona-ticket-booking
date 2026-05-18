namespace TicketBooking.Contracts;

/// <summary>Published by BookingService when a user creates a booking.</summary>
public record TicketsReservedEvent(Guid BookingId, Guid EventId, int Quantity);

namespace TicketBooking.Contracts;

/// <summary>Published by CatalogService when a seat reservation cannot be fulfilled.</summary>
public record ReservationFailedEvent(Guid BookingId, Guid EventId, string Reason);

using TicketBooking.Contracts;

namespace CatalogService.Application.Interfaces;

/// <summary>Handles ticket inventory adjustments driven by booking events.</summary>
public interface IInventoryService
{
    /// <summary>Decrements available seats when tickets are reserved. Publishes ReservationFailed if insufficient seats.</summary>
    Task HandleTicketsReservedAsync(TicketsReservedEvent message);

    /// <summary>Increments available seats when a booking is cancelled.</summary>
    Task HandleBookingCancelledAsync(BookingCancelledEvent message);
}

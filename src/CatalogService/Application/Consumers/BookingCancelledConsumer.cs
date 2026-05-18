using CatalogService.Application.Interfaces;
using MassTransit;
using TicketBooking.Contracts;

namespace CatalogService.Application.Consumers;

/// <summary>
/// MassTransit consumer that handles <see cref="BookingCancelledEvent"/> messages
/// published by the Booking Service. Delegates inventory logic to <see cref="IInventoryService"/>.
/// Implements Requirements 7.1, 7.2.
/// </summary>
public class BookingCancelledConsumer : IConsumer<BookingCancelledEvent>
{
    private readonly IInventoryService _inventoryService;

    public BookingCancelledConsumer(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    public async Task Consume(ConsumeContext<BookingCancelledEvent> context)
    {
        await _inventoryService.HandleBookingCancelledAsync(context.Message);
    }
}

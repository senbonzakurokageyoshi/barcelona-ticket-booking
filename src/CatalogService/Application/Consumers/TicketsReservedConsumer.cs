using CatalogService.Application.Interfaces;
using MassTransit;
using TicketBooking.Contracts;

namespace CatalogService.Application.Consumers;

/// <summary>
/// MassTransit consumer that handles <see cref="TicketsReservedEvent"/> messages
/// published by the Booking Service. Delegates inventory logic to <see cref="IInventoryService"/>.
/// Implements Requirements 7.1, 7.2.
/// </summary>
public class TicketsReservedConsumer : IConsumer<TicketsReservedEvent>
{
    private readonly IInventoryService _inventoryService;

    public TicketsReservedConsumer(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    public async Task Consume(ConsumeContext<TicketsReservedEvent> context)
    {
        await _inventoryService.HandleTicketsReservedAsync(context.Message);
    }
}

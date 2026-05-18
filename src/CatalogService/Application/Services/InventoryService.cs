using CatalogService.Application.Interfaces;
using MassTransit;
using TicketBooking.Contracts;

namespace CatalogService.Application.Services;

/// <summary>
/// Adjusts ticket inventory in response to booking domain events.
/// Implements Requirements 3.1–3.5.
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly IEventRepository _eventRepository;
    private readonly ICacheService _cache;
    private readonly IPublishEndpoint _publishEndpoint;

    public InventoryService(
        IEventRepository eventRepository,
        ICacheService cache,
        IPublishEndpoint publishEndpoint)
    {
        _eventRepository = eventRepository;
        _cache = cache;
        _publishEndpoint = publishEndpoint;
    }

    /// <inheritdoc/>
    public async Task HandleTicketsReservedAsync(TicketsReservedEvent message)
    {
        var ev = await _eventRepository.GetByIdAsync(message.EventId);
        if (ev is null)
        {
            await _publishEndpoint.Publish(new ReservationFailedEvent(
                message.BookingId,
                message.EventId,
                $"Event '{message.EventId}' not found."));
            return;
        }

        if (ev.AvailableSeats < message.Quantity)
        {
            await _publishEndpoint.Publish(new ReservationFailedEvent(
                message.BookingId,
                message.EventId,
                $"Insufficient seats. Requested {message.Quantity}, available {ev.AvailableSeats}."));
            return;
        }

        ev.AvailableSeats -= message.Quantity;
        ev.IsSoldOut = ev.AvailableSeats == 0;

        await _eventRepository.UpdateAsync(ev);

        await _cache.RemoveAsync($"event:{ev.Id}");
        await _cache.RemoveByPatternAsync("events:filter:*");
    }

    /// <inheritdoc/>
    public async Task HandleBookingCancelledAsync(BookingCancelledEvent message)
    {
        var ev = await _eventRepository.GetByIdAsync(message.EventId);
        if (ev is null)
            return; // Event may have been deleted; nothing to restore

        ev.AvailableSeats += message.Quantity;

        if (ev.AvailableSeats > ev.TotalSeats)
            ev.AvailableSeats = ev.TotalSeats;

        ev.IsSoldOut = ev.AvailableSeats == 0;

        await _eventRepository.UpdateAsync(ev);

        await _cache.RemoveAsync($"event:{ev.Id}");
        await _cache.RemoveByPatternAsync("events:filter:*");
    }
}

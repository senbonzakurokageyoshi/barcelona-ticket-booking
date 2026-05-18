using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using MassTransit;
using TicketBooking.Contracts;

namespace BookingService.Application.Consumers;

/// <summary>
/// MassTransit consumer that handles <see cref="ReservationFailedEvent"/> messages
/// published by the Catalog Service. Transitions the matching Booking to Failed status.
/// Implements Requirements 4.3, 7.2.
/// </summary>
public class ReservationFailedConsumer : IConsumer<ReservationFailedEvent>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly ILogger<ReservationFailedConsumer> _logger;

    public ReservationFailedConsumer(
        IBookingRepository bookingRepository,
        ILogger<ReservationFailedConsumer> logger)
    {
        _bookingRepository = bookingRepository;
        _logger = logger;
    }

    /// <summary>
    /// Sets the booking status to Failed when a reservation cannot be fulfilled.
    /// Requirement 4.3: Booking_Service SHALL update the Booking status to "Failed".
    /// </summary>
    public async Task Consume(ConsumeContext<ReservationFailedEvent> context)
    {
        var message = context.Message;

        var booking = await _bookingRepository.GetByIdAsync(message.BookingId);
        if (booking is null)
        {
            _logger.LogWarning(
                "ReservationFailed received for unknown BookingId {BookingId}. Ignoring.",
                message.BookingId);
            return;
        }

        if (booking.Status != BookingStatus.Pending)
        {
            _logger.LogWarning(
                "ReservationFailed received for BookingId {BookingId} with status {Status}. Ignoring.",
                message.BookingId, booking.Status);
            return;
        }

        booking.Status = BookingStatus.Failed;
        booking.UpdatedAt = DateTime.UtcNow;

        await _bookingRepository.UpdateAsync(booking);

        _logger.LogInformation(
            "Booking {BookingId} transitioned to Failed. Reason: {Reason}",
            message.BookingId, message.Reason);
    }
}

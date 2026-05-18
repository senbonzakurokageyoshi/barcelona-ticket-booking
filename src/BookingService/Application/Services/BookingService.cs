using BookingService.Application.DTOs;
using BookingService.Application.Exceptions;
using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using MassTransit;
using TicketBooking.Contracts;
using TicketBooking.Shared;

namespace BookingService.Application.Services;

/// <summary>
/// Implements booking lifecycle use cases.
/// Implements Requirements 4.1, 4.2, 4.4, 4.5, 5.1, 5.2, 5.3, 5.4.
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IPublishEndpoint _publishEndpoint;

    public BookingService(IBookingRepository bookingRepository, IPublishEndpoint publishEndpoint)
    {
        _bookingRepository = bookingRepository;
        _publishEndpoint = publishEndpoint;
    }

    /// <inheritdoc/>
    /// <remarks>Requirement 4.1: Creates a Pending booking. Requirement 4.2: Publishes TicketsReservedEvent.</remarks>
    public async Task<BookingDto> CreateBookingAsync(CreateBookingRequest request, Guid userId)
    {
        if (request.Quantity < 1 || request.Quantity > 10)
            throw new BadRequestException("Quantity must be between 1 and 10.");

        if (request.EventId == Guid.Empty)
            throw new NotFoundException($"Event '{request.EventId}' not found.");

        var booking = new Booking
        {
            UserId = userId,
            EventId = request.EventId,
            EventTitle = request.EventTitle,
            Quantity = request.Quantity,
            TotalPrice = request.TicketPrice * request.Quantity,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        var created = await _bookingRepository.CreateAsync(booking);

        await _publishEndpoint.Publish(new TicketsReservedEvent(created.Id, created.EventId, created.Quantity));

        return MapToDto(created);
    }

    /// <inheritdoc/>
    /// <remarks>Requirement 5.2: Cancels booking and publishes BookingCancelledEvent. Requirement 5.3: Ownership check. Requirement 5.4: Status check.</remarks>
    public async Task CancelBookingAsync(Guid bookingId, Guid userId, bool isAdmin)
    {
        var booking = await _bookingRepository.GetByIdAsync(bookingId)
            ?? throw new NotFoundException($"Booking '{bookingId}' not found.");

        if (!isAdmin && booking.UserId != userId)
            throw new ForbiddenException("You do not have permission to cancel this booking.");

        if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Failed)
            throw new BadRequestException($"Booking cannot be cancelled because its status is '{booking.Status}'.");

        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAt = DateTime.UtcNow;

        await _bookingRepository.UpdateAsync(booking);

        await _publishEndpoint.Publish(new BookingCancelledEvent(booking.Id, booking.EventId, booking.Quantity));
    }

    /// <inheritdoc/>
    /// <remarks>Requirement 5.1: Returns only bookings belonging to the user.</remarks>
    public async Task<PagedResult<BookingDto>> GetUserBookingsAsync(Guid userId, int page, int size)
    {
        var result = await _bookingRepository.GetByUserAsync(userId, page, size);
        return new PagedResult<BookingDto>(
            result.Items.Select(MapToDto).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    /// <inheritdoc/>
    /// <remarks>Requirement 5.5: Admin can see all bookings with pagination.</remarks>
    public async Task<PagedResult<BookingDto>> GetAllBookingsAsync(int page, int size)
    {
        var result = await _bookingRepository.GetAllAsync(page, size);
        return new PagedResult<BookingDto>(
            result.Items.Select(MapToDto).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);
    }

    private static BookingDto MapToDto(Booking b) => new()
    {
        Id = b.Id,
        UserId = b.UserId,
        EventId = b.EventId,
        EventTitle = b.EventTitle,
        Quantity = b.Quantity,
        TotalPrice = b.TotalPrice,
        Status = b.Status,
        CreatedAt = b.CreatedAt,
        UpdatedAt = b.UpdatedAt
    };
}

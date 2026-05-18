using BookingService.Application.DTOs;
using TicketBooking.Shared;

namespace BookingService.Application.Interfaces;

/// <summary>Use-case contract for booking management.</summary>
public interface IBookingService
{
    Task<BookingDto> CreateBookingAsync(CreateBookingRequest request, Guid userId);
    Task CancelBookingAsync(Guid bookingId, Guid userId, bool isAdmin);
    Task<PagedResult<BookingDto>> GetUserBookingsAsync(Guid userId, int page, int size);
    Task<PagedResult<BookingDto>> GetAllBookingsAsync(int page, int size);
}

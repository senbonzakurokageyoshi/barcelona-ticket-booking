using BookingService.Domain.Entities;
using TicketBooking.Shared;

namespace BookingService.Application.Interfaces;

/// <summary>Data access contract for Booking entities.</summary>
public interface IBookingRepository
{
    Task<PagedResult<Booking>> GetByUserAsync(Guid userId, int page, int size);
    Task<PagedResult<Booking>> GetAllAsync(int page, int size);
    Task<Booking?> GetByIdAsync(Guid id);
    Task<Booking> CreateAsync(Booking entity);
    Task UpdateAsync(Booking entity);
}

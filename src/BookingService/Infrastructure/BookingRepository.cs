using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Shared;

namespace BookingService.Infrastructure;

/// <summary>
/// EF Core implementation of <see cref="IBookingRepository"/>.
/// Supports user-scoped and admin-scoped queries with pagination.
/// Requirements: 4.3, 5.1, 5.5
/// </summary>
public class BookingRepository : IBookingRepository
{
    private readonly BookingDbContext _db;

    public BookingRepository(BookingDbContext db) => _db = db;

    /// <inheritdoc/>
    /// <remarks>Requirement 5.1: Returns only bookings belonging to the specified user.</remarks>
    public async Task<PagedResult<Booking>> GetByUserAsync(Guid userId, int page, int size)
    {
        var query = _db.Bookings
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return new PagedResult<Booking>(items, totalCount, page, size);
    }

    /// <inheritdoc/>
    /// <remarks>Requirement 5.5: Admin can retrieve all bookings with pagination.</remarks>
    public async Task<PagedResult<Booking>> GetAllAsync(int page, int size)
    {
        var query = _db.Bookings.OrderByDescending(b => b.CreatedAt);

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();

        return new PagedResult<Booking>(items, totalCount, page, size);
    }

    /// <inheritdoc/>
    public async Task<Booking?> GetByIdAsync(Guid id) =>
        await _db.Bookings.FindAsync(id);

    /// <inheritdoc/>
    public async Task<Booking> CreateAsync(Booking entity)
    {
        _db.Bookings.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Booking entity)
    {
        _db.Bookings.Update(entity);
        await _db.SaveChangesAsync();
    }
}

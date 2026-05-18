using CatalogService.Application.DTOs;
using CatalogService.Application.Interfaces;
using CatalogService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Shared;

namespace CatalogService.Infrastructure;

/// <summary>EF Core implementation of <see cref="IEventRepository"/> with LINQ filtering.</summary>
public class EventRepository : IEventRepository
{
    private readonly CatalogDbContext _db;

    public EventRepository(CatalogDbContext db) => _db = db;

    /// <inheritdoc/>
    public async Task<PagedResult<Event>> GetFilteredAsync(EventFilter filter)
    {
        var query = _db.Events.Include(e => e.Venue).AsQueryable();

        if (filter.StartDateFrom.HasValue)
            query = query.Where(e => e.StartDate >= filter.StartDateFrom.Value);

        if (filter.StartDateTo.HasValue)
            query = query.Where(e => e.StartDate <= filter.StartDateTo.Value);

        if (filter.VenueId.HasValue)
            query = query.Where(e => e.VenueId == filter.VenueId.Value);

        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(e => e.Category == filter.Category);

        if (filter.MinAvailableSeats.HasValue)
            query = query.Where(e => e.AvailableSeats >= filter.MinAvailableSeats.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(e => e.StartDate)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        return new PagedResult<Event>(items, totalCount, filter.Page, filter.PageSize);
    }

    /// <inheritdoc/>
    public async Task<Event?> GetByIdAsync(Guid id) =>
        await _db.Events.Include(e => e.Venue).FirstOrDefaultAsync(e => e.Id == id);

    /// <inheritdoc/>
    public async Task<Event> CreateAsync(Event entity)
    {
        _db.Events.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Event entity)
    {
        _db.Events.Update(entity);
        await _db.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.Events.FindAsync(id);
        if (entity is not null)
        {
            _db.Events.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}

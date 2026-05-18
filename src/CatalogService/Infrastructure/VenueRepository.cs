using CatalogService.Application.Interfaces;
using CatalogService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Shared;

namespace CatalogService.Infrastructure;

/// <summary>EF Core implementation of <see cref="IVenueRepository"/>.</summary>
public class VenueRepository : IVenueRepository
{
    private readonly CatalogDbContext _db;

    public VenueRepository(CatalogDbContext db) => _db = db;

    /// <inheritdoc/>
    public async Task<PagedResult<Venue>> GetAllAsync(int page, int pageSize)
    {
        var totalCount = await _db.Venues.CountAsync();
        var items = await _db.Venues
            .OrderBy(v => v.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Venue>(items, totalCount, page, pageSize);
    }

    /// <inheritdoc/>
    public async Task<Venue?> GetByIdAsync(Guid id) =>
        await _db.Venues.FindAsync(id);

    /// <inheritdoc/>
    public async Task<Venue> CreateAsync(Venue entity)
    {
        _db.Venues.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(Venue entity)
    {
        _db.Venues.Update(entity);
        await _db.SaveChangesAsync();
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _db.Venues.FindAsync(id);
        if (entity is not null)
        {
            _db.Venues.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}

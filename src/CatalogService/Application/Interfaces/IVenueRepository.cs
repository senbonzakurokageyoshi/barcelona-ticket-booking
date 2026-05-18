using CatalogService.Domain.Entities;
using TicketBooking.Shared;

namespace CatalogService.Application.Interfaces;

/// <summary>Data access contract for Venue entities.</summary>
public interface IVenueRepository
{
    Task<PagedResult<Venue>> GetAllAsync(int page, int pageSize);
    Task<Venue?> GetByIdAsync(Guid id);
    Task<Venue> CreateAsync(Venue entity);
    Task UpdateAsync(Venue entity);
    Task DeleteAsync(Guid id);
}

using CatalogService.Application.DTOs;
using CatalogService.Domain.Entities;
using TicketBooking.Shared;

namespace CatalogService.Application.Interfaces;

/// <summary>Data access contract for Event entities.</summary>
public interface IEventRepository
{
    Task<PagedResult<Event>> GetFilteredAsync(EventFilter filter);
    Task<Event?> GetByIdAsync(Guid id);
    Task<Event> CreateAsync(Event entity);
    Task UpdateAsync(Event entity);
    Task DeleteAsync(Guid id);
}

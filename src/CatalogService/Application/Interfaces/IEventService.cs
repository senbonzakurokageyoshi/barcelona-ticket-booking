using CatalogService.Application.DTOs;
using TicketBooking.Shared;

namespace CatalogService.Application.Interfaces;

/// <summary>Use-case contract for event management.</summary>
public interface IEventService
{
    Task<PagedResult<EventDto>> GetFilteredAsync(EventFilter filter);
    Task<EventDto?> GetByIdAsync(Guid id);
    Task<EventDto> CreateAsync(CreateEventRequest request);
    Task<EventDto> UpdateAsync(Guid id, UpdateEventRequest request);
    Task DeleteAsync(Guid id);
}

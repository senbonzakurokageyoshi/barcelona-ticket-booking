using CatalogService.Application.DTOs;
using TicketBooking.Shared;

namespace CatalogService.Application.Interfaces;

/// <summary>Use-case contract for venue management.</summary>
public interface IVenueService
{
    Task<PagedResult<VenueDto>> GetAllAsync(int page, int pageSize);
    Task<VenueDto?> GetByIdAsync(Guid id);
    Task<VenueDto> CreateAsync(CreateVenueRequest request);
    Task<VenueDto> UpdateAsync(Guid id, UpdateVenueRequest request);
    Task DeleteAsync(Guid id);
}

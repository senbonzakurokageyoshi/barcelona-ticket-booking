using CatalogService.Application.DTOs;
using CatalogService.Application.Exceptions;
using CatalogService.Application.Interfaces;
using CatalogService.Domain.Entities;
using TicketBooking.Shared;

namespace CatalogService.Application.Services;

/// <summary>Implements venue management use cases.</summary>
public class VenueService : IVenueService
{
    private readonly IVenueRepository _venueRepository;
    private readonly ICacheService _cache;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    public VenueService(IVenueRepository venueRepository, ICacheService cache)
    {
        _venueRepository = venueRepository;
        _cache = cache;
    }

    /// <inheritdoc/>
    public async Task<PagedResult<VenueDto>> GetAllAsync(int page, int pageSize)
    {
        var cacheKey = $"venues:page:{page}:size:{pageSize}";

        var cached = await _cache.GetAsync<PagedResult<VenueDto>>(cacheKey);
        if (cached is not null)
            return cached;

        var result = await _venueRepository.GetAllAsync(page, pageSize);
        var dtoResult = new PagedResult<VenueDto>(
            result.Items.Select(MapToDto).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);

        await _cache.SetAsync(cacheKey, dtoResult, CacheTtl);
        return dtoResult;
    }

    /// <inheritdoc/>
    public async Task<VenueDto?> GetByIdAsync(Guid id)
    {
        var cacheKey = $"venue:{id}";

        var cached = await _cache.GetAsync<VenueDto>(cacheKey);
        if (cached is not null)
            return cached;

        var entity = await _venueRepository.GetByIdAsync(id);
        if (entity is null)
            return null;

        var dto = MapToDto(entity);
        await _cache.SetAsync(cacheKey, dto, CacheTtl);
        return dto;
    }

    /// <inheritdoc/>
    public async Task<VenueDto> CreateAsync(CreateVenueRequest request)
    {
        var entity = new Venue
        {
            Name = request.Name,
            Address = request.Address,
            City = request.City,
            TotalCapacity = request.TotalCapacity
        };

        var created = await _venueRepository.CreateAsync(entity);
        await _cache.RemoveByPatternAsync("venues:page:*");
        return MapToDto(created);
    }

    /// <inheritdoc/>
    public async Task<VenueDto> UpdateAsync(Guid id, UpdateVenueRequest request)
    {
        var entity = await _venueRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Venue '{id}' not found.");

        if (request.Name is not null) entity.Name = request.Name;
        if (request.Address is not null) entity.Address = request.Address;
        if (request.City is not null) entity.City = request.City;
        if (request.TotalCapacity.HasValue) entity.TotalCapacity = request.TotalCapacity.Value;

        await _venueRepository.UpdateAsync(entity);

        await _cache.RemoveAsync($"venue:{id}");
        await _cache.RemoveByPatternAsync("venues:page:*");

        return MapToDto(entity);
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _venueRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Venue '{id}' not found.");

        await _venueRepository.DeleteAsync(entity.Id);

        await _cache.RemoveAsync($"venue:{id}");
        await _cache.RemoveByPatternAsync("venues:page:*");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static VenueDto MapToDto(Venue v) => new()
    {
        Id = v.Id,
        Name = v.Name,
        Address = v.Address,
        City = v.City,
        TotalCapacity = v.TotalCapacity
    };
}

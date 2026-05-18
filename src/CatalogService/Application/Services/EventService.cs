using CatalogService.Application.DTOs;
using CatalogService.Application.Exceptions;
using CatalogService.Application.Interfaces;
using CatalogService.Domain.Entities;
using TicketBooking.Shared;

namespace CatalogService.Application.Services;

/// <summary>Implements event management use cases with cache read-through and invalidation.</summary>
public class EventService : IEventService
{
    private readonly IEventRepository _eventRepository;
    private readonly IVenueRepository _venueRepository;
    private readonly ICacheService _cache;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public EventService(
        IEventRepository eventRepository,
        IVenueRepository venueRepository,
        ICacheService cache)
    {
        _eventRepository = eventRepository;
        _venueRepository = venueRepository;
        _cache = cache;
    }

    /// <inheritdoc/>
    public async Task<PagedResult<EventDto>> GetFilteredAsync(EventFilter filter)
    {
        var cacheKey = BuildFilterCacheKey(filter);

        var cached = await _cache.GetAsync<PagedResult<EventDto>>(cacheKey);
        if (cached is not null)
            return cached;

        var result = await _eventRepository.GetFilteredAsync(filter);
        var dtoResult = new PagedResult<EventDto>(
            result.Items.Select(MapToDto).ToList(),
            result.TotalCount,
            result.Page,
            result.PageSize);

        await _cache.SetAsync(cacheKey, dtoResult, CacheTtl);
        return dtoResult;
    }

    /// <inheritdoc/>
    public async Task<EventDto?> GetByIdAsync(Guid id)
    {
        var cacheKey = $"event:{id}";

        var cached = await _cache.GetAsync<EventDto>(cacheKey);
        if (cached is not null)
            return cached;

        var entity = await _eventRepository.GetByIdAsync(id);
        if (entity is null)
            return null;

        var dto = MapToDto(entity);
        await _cache.SetAsync(cacheKey, dto, CacheTtl);
        return dto;
    }

    /// <inheritdoc/>
    public async Task<EventDto> CreateAsync(CreateEventRequest request)
    {
        var venue = await _venueRepository.GetByIdAsync(request.VenueId)
            ?? throw new NotFoundException($"Venue '{request.VenueId}' not found.");

        var entity = new Event
        {
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TicketPrice = request.TicketPrice,
            TotalSeats = request.TotalSeats,
            AvailableSeats = request.TotalSeats,
            IsSoldOut = false,
            VenueId = request.VenueId,
            Venue = venue
        };

        var created = await _eventRepository.CreateAsync(entity);
        return MapToDto(created);
    }

    /// <inheritdoc/>
    public async Task<EventDto> UpdateAsync(Guid id, UpdateEventRequest request)
    {
        var entity = await _eventRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Event '{id}' not found.");

        if (request.Title is not null) entity.Title = request.Title;
        if (request.Description is not null) entity.Description = request.Description;
        if (request.Category is not null) entity.Category = request.Category;
        if (request.StartDate.HasValue) entity.StartDate = request.StartDate.Value;
        if (request.EndDate.HasValue) entity.EndDate = request.EndDate.Value;
        if (request.TicketPrice.HasValue) entity.TicketPrice = request.TicketPrice.Value;
        if (request.TotalSeats.HasValue)
        {
            var diff = request.TotalSeats.Value - entity.TotalSeats;
            entity.TotalSeats = request.TotalSeats.Value;
            entity.AvailableSeats = Math.Max(0, entity.AvailableSeats + diff);
            entity.IsSoldOut = entity.AvailableSeats == 0;
        }

        await _eventRepository.UpdateAsync(entity);

        await _cache.RemoveAsync($"event:{id}");
        await _cache.RemoveByPatternAsync("events:filter:*");

        return MapToDto(entity);
    }

    /// <inheritdoc/>
    public async Task DeleteAsync(Guid id)
    {
        var entity = await _eventRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Event '{id}' not found.");

        await _eventRepository.DeleteAsync(entity.Id);

        await _cache.RemoveAsync($"event:{id}");
        await _cache.RemoveByPatternAsync("events:filter:*");
    }

    private static EventDto MapToDto(Event e) => new()
    {
        Id = e.Id,
        Title = e.Title,
        Description = e.Description,
        Category = e.Category,
        StartDate = e.StartDate,
        EndDate = e.EndDate,
        TicketPrice = e.TicketPrice,
        TotalSeats = e.TotalSeats,
        AvailableSeats = e.AvailableSeats,
        IsSoldOut = e.IsSoldOut,
        VenueId = e.VenueId,
        VenueName = e.Venue?.Name ?? string.Empty
    };

    private static string BuildFilterCacheKey(EventFilter f) =>
        $"events:filter:{f.StartDateFrom:yyyyMMdd}:{f.StartDateTo:yyyyMMdd}:{f.VenueId}:{f.Category}:{f.MinAvailableSeats}:{f.Page}:{f.PageSize}";
}

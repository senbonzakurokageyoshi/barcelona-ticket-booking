using CatalogService.Application.DTOs;
using CatalogService.Application.Exceptions;
using CatalogService.Application.Interfaces;
using CatalogService.Application.Services;
using CatalogService.Domain.Entities;
using Moq;
using TicketBooking.Shared;
using Xunit;

namespace CatalogService.Tests.Unit;

public class EventServiceTests
{
    private readonly Mock<IEventRepository> _eventRepoMock = new();
    private readonly Mock<IVenueRepository> _venueRepoMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly EventService _sut;

    public EventServiceTests()
    {
        // Default: cache always returns null (cache miss) for both typed variants used in EventService
        _cacheMock
            .Setup(c => c.GetAsync<EventDto>(It.IsAny<string>()))
            .ReturnsAsync((EventDto?)null);
        _cacheMock
            .Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>()))
            .ReturnsAsync((PagedResult<EventDto>?)null);

        _sut = new EventService(_eventRepoMock.Object, _venueRepoMock.Object, _cacheMock.Object);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Venue MakeVenue(Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = "Test Venue",
        Address = "123 Main St",
        City = "Testville",
        TotalCapacity = 500
    };

    private static Event MakeEvent(Guid venueId, int totalSeats = 100) => new()
    {
        Id = Guid.NewGuid(),
        Title = "Test Event",
        Description = "Desc",
        Category = "Music",
        StartDate = DateTime.UtcNow.AddDays(10),
        EndDate = DateTime.UtcNow.AddDays(10).AddHours(3),
        TicketPrice = 50m,
        TotalSeats = totalSeats,
        AvailableSeats = totalSeats,
        IsSoldOut = false,
        VenueId = venueId,
        Venue = MakeVenue(venueId)
    };

    // ── Create ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsEventDtoWithCorrectFields()
    {
        // Arrange
        var venue = MakeVenue();
        var request = new CreateEventRequest
        {
            Title = "Rock Night",
            Description = "A great show",
            Category = "Music",
            StartDate = DateTime.UtcNow.AddDays(5),
            EndDate = DateTime.UtcNow.AddDays(5).AddHours(2),
            TicketPrice = 30m,
            TotalSeats = 200,
            VenueId = venue.Id
        };

        _venueRepoMock.Setup(r => r.GetByIdAsync(venue.Id)).ReturnsAsync(venue);
        _eventRepoMock
            .Setup(r => r.CreateAsync(It.IsAny<Event>()))
            .ReturnsAsync((Event e) => e);

        // Act
        var result = await _sut.CreateAsync(request);

        // Assert
        Assert.Equal(request.Title, result.Title);
        Assert.Equal(request.TotalSeats, result.TotalSeats);
        Assert.Equal(request.TotalSeats, result.AvailableSeats); // AvailableSeats == TotalSeats on creation
        Assert.False(result.IsSoldOut);
        Assert.Equal(venue.Id, result.VenueId);
    }

    [Fact]
    public async Task CreateAsync_VenueNotFound_ThrowsNotFoundException()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            Title = "Event",
            Category = "Music",
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(1).AddHours(2),
            TotalSeats = 50,
            VenueId = Guid.NewGuid()
        };

        _venueRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Venue?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(request));
    }

    // ── Update — cache invalidation ───────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ExistingEvent_InvalidatesCache()
    {
        // Arrange
        var venue = MakeVenue();
        var ev = MakeEvent(venue.Id);
        var request = new UpdateEventRequest { Title = "Updated Title" };

        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Event>())).Returns(Task.CompletedTask);

        // Act
        await _sut.UpdateAsync(ev.Id, request);

        // Assert — cache entry for the specific event is removed
        _cacheMock.Verify(c => c.RemoveAsync($"event:{ev.Id}"), Times.Once);
        // Assert — filter cache entries are also invalidated
        _cacheMock.Verify(c => c.RemoveByPatternAsync("events:filter:*"), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_EventNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _eventRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Event?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.UpdateAsync(Guid.NewGuid(), new UpdateEventRequest()));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFieldsCorrectly()
    {
        // Arrange
        var venue = MakeVenue();
        var ev = MakeEvent(venue.Id);
        var request = new UpdateEventRequest { Title = "New Title", Category = "Sports" };

        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Event>())).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.UpdateAsync(ev.Id, request);

        // Assert
        Assert.Equal("New Title", result.Title);
        Assert.Equal("Sports", result.Category);
    }

    // ── Delete — cache invalidation ───────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingEvent_InvalidatesCache()
    {
        // Arrange
        var venue = MakeVenue();
        var ev = MakeEvent(venue.Id);

        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        _eventRepoMock.Setup(r => r.DeleteAsync(ev.Id)).Returns(Task.CompletedTask);

        // Act
        await _sut.DeleteAsync(ev.Id);

        // Assert — both specific and filter cache entries are invalidated
        _cacheMock.Verify(c => c.RemoveAsync($"event:{ev.Id}"), Times.Once);
        _cacheMock.Verify(c => c.RemoveByPatternAsync("events:filter:*"), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_EventNotFound_ThrowsNotFoundException()
    {
        // Arrange
        _eventRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Event?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(Guid.NewGuid()));
    }

    // ── Filter / GetFiltered ──────────────────────────────────────────────────

    [Fact]
    public async Task GetFilteredAsync_CacheMiss_QueriesRepositoryAndCachesResult()
    {
        // Arrange
        var venue = MakeVenue();
        var events = new List<Event> { MakeEvent(venue.Id), MakeEvent(venue.Id) };
        var pagedEvents = new PagedResult<Event>(events, 2, 1, 20);
        var filter = new EventFilter { Category = "Music", Page = 1, PageSize = 20 };

        _cacheMock
            .Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>()))
            .ReturnsAsync((PagedResult<EventDto>?)null);

        _eventRepoMock.Setup(r => r.GetFilteredAsync(filter)).ReturnsAsync(pagedEvents);

        // Act
        var result = await _sut.GetFilteredAsync(filter);

        // Assert
        Assert.Equal(2, result.Items.Count);
        _cacheMock.Verify(c => c.SetAsync(It.IsAny<string>(), It.IsAny<PagedResult<EventDto>>(), It.IsAny<TimeSpan>()), Times.Once);
    }

    [Fact]
    public async Task GetFilteredAsync_CacheHit_ReturnsCachedResultWithoutQueryingRepo()
    {
        // Arrange
        var cachedResult = new PagedResult<EventDto>(
            new List<EventDto> { new() { Id = Guid.NewGuid(), Title = "Cached Event" } },
            1, 1, 20);
        var filter = new EventFilter { Page = 1, PageSize = 20 };

        _cacheMock
            .Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>()))
            .ReturnsAsync(cachedResult);

        // Act
        var result = await _sut.GetFilteredAsync(filter);

        // Assert — repository is never called when cache hits
        var single = Assert.Single(result.Items);
        Assert.Equal("Cached Event", single.Title);
        _eventRepoMock.Verify(r => r.GetFilteredAsync(It.IsAny<EventFilter>()), Times.Never);
    }
}

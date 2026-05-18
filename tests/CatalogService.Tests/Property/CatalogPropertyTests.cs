// Feature: ticket-booking-system, Property 6: CRUD round-trip for catalog entities
// Feature: ticket-booking-system, Property 7: Event creation invariants
// Feature: ticket-booking-system, Property 8: Filter correctness
// Feature: ticket-booking-system, Property 9: Cache invalidation on write

using CatalogService.Application.DTOs;
using CatalogService.Application.Interfaces;
using CatalogService.Application.Services;
using CatalogService.Domain.Entities;
using FsCheck;
using FsCheck.Xunit;
using Moq;
using TicketBooking.Shared;
using Xunit;

namespace CatalogService.Tests.Property;

// ─────────────────────────────────────────────────────────────────────────────
// Generators
// ─────────────────────────────────────────────────────────────────────────────

public static class CatalogGenerators
{
    public static Gen<string> NonEmptyString(int maxLen = 50) =>
        Gen.Choose(1, maxLen)
           .SelectMany(len => Gen.Elements<char>("abcdefghijklmnopqrstuvwxyz ".ToCharArray())
               .ArrayOf(len)
               .Select(chars => new string(chars).Trim())
               .Where(s => s.Length > 0));

    public static Gen<Guid> NewGuid() => Gen.Fresh(Guid.NewGuid);

    public static Gen<Venue> ValidVenue() =>
        from id in NewGuid()
        from name in NonEmptyString()
        from city in NonEmptyString()
        from capacity in Gen.Choose(10, 10000)
        select new Venue
        {
            Id = id,
            Name = name,
            Address = "123 Test St",
            City = city,
            TotalCapacity = capacity
        };

    public static Gen<CreateEventRequest> ValidCreateEventRequest(Guid venueId) =>
        from title in NonEmptyString()
        from category in NonEmptyString(20)
        from seats in Gen.Choose(1, 500)
        from price in Gen.Choose(0, 500)
        from daysAhead in Gen.Choose(1, 365)
        select new CreateEventRequest
        {
            Title = title,
            Description = "Test description",
            Category = category,
            StartDate = DateTime.UtcNow.AddDays(daysAhead),
            EndDate = DateTime.UtcNow.AddDays(daysAhead).AddHours(3),
            TicketPrice = price,
            TotalSeats = seats,
            VenueId = venueId
        };

    public static Gen<Event> ValidEvent(Guid? venueId = null) =>
        from venue in ValidVenue()
        from title in NonEmptyString()
        from category in NonEmptyString(20)
        from seats in Gen.Choose(1, 500)
        from price in Gen.Choose(0, 500)
        from daysAhead in Gen.Choose(1, 365)
        let vid = venueId ?? venue.Id
        select new Event
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = "Desc",
            Category = category,
            StartDate = DateTime.UtcNow.AddDays(daysAhead),
            EndDate = DateTime.UtcNow.AddDays(daysAhead).AddHours(3),
            TicketPrice = price,
            TotalSeats = seats,
            AvailableSeats = seats,
            IsSoldOut = false,
            VenueId = vid,
            Venue = venue
        };

    /// <summary>Generates a list of 1–10 events all satisfying a given category filter.</summary>
    public static Gen<(List<Event> Events, string Category)> EventsWithCategory() =>
        from category in NonEmptyString(15)
        from count in Gen.Choose(1, 10)
        from events in Gen.Sequence(Enumerable.Range(0, count).Select(_ => ValidEvent()))
        let matchingEvents = events.Select(e => { e.Category = category; return e; }).ToList()
        select (matchingEvents, category);
}

// ─────────────────────────────────────────────────────────────────────────────
// Shared factory
// ─────────────────────────────────────────────────────────────────────────────

internal static class EventServiceFactory
{
    public static (EventService Sut, Mock<IEventRepository> EventRepo, Mock<IVenueRepository> VenueRepo, Mock<ICacheService> Cache)
        Create()
    {
        var eventRepo = new Mock<IEventRepository>();
        var venueRepo = new Mock<IVenueRepository>();
        var cache = new Mock<ICacheService>();

        // Default: cache miss
        cache.Setup(c => c.GetAsync<EventDto>(It.IsAny<string>())).ReturnsAsync((EventDto?)null);
        cache.Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>())).ReturnsAsync((PagedResult<EventDto>?)null);

        var sut = new EventService(eventRepo.Object, venueRepo.Object, cache.Object);
        return (sut, eventRepo, venueRepo, cache);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 6: CRUD round-trip for catalog entities
// Validates: Requirements 2.1, 2.2
// ─────────────────────────────────────────────────────────────────────────────

public class CrudRoundTripPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property CreateThenRead_ReturnsMatchingData()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidVenue().ToArbitrary(),
            venue =>
            {
                var (sut, eventRepo, venueRepo, cache) = EventServiceFactory.Create();
                var request = CatalogGenerators.ValidCreateEventRequest(venue.Id)
                    .Sample(0, 1).First();

                venueRepo.Setup(r => r.GetByIdAsync(venue.Id)).ReturnsAsync(venue);
                eventRepo.Setup(r => r.CreateAsync(It.IsAny<Event>()))
                         .ReturnsAsync((Event e) => e);

                var created = sut.CreateAsync(request).GetAwaiter().GetResult();

                // Read-after-create: title and venue must match
                return created.Title == request.Title
                    && created.VenueId == request.VenueId
                    && created.TotalSeats == request.TotalSeats;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property UpdateThenRead_ReflectsChange()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidEvent().ToArbitrary(),
            CatalogGenerators.NonEmptyString(40).ToArbitrary(),
            (ev, newTitle) =>
            {
                var (sut, eventRepo, venueRepo, cache) = EventServiceFactory.Create();
                var updateRequest = new UpdateEventRequest { Title = newTitle };

                eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
                eventRepo.Setup(r => r.UpdateAsync(It.IsAny<Event>())).Returns(Task.CompletedTask);

                var updated = sut.UpdateAsync(ev.Id, updateRequest).GetAwaiter().GetResult();

                return updated.Title == newTitle;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property DeleteThenGet_ReturnsNull()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidEvent().ToArbitrary(),
            ev =>
            {
                var (sut, eventRepo, venueRepo, cache) = EventServiceFactory.Create();

                // Setup delete path
                eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
                eventRepo.Setup(r => r.DeleteAsync(ev.Id)).Returns(Task.CompletedTask);

                sut.DeleteAsync(ev.Id).GetAwaiter().GetResult();

                // After delete, GetByIdAsync returns null
                eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync((Event?)null);
                var afterDelete = sut.GetByIdAsync(ev.Id).GetAwaiter().GetResult();

                return afterDelete == null;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 7: Event creation invariants
// Validates: Requirements 2.3
// ─────────────────────────────────────────────────────────────────────────────

public class EventCreationInvariantsPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property CreatedEvent_AvailableSeatsEqualsTotalSeats()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidVenue().ToArbitrary(),
            venue =>
            {
                var (sut, eventRepo, venueRepo, _) = EventServiceFactory.Create();
                var request = CatalogGenerators.ValidCreateEventRequest(venue.Id)
                    .Sample(0, 1).First();

                venueRepo.Setup(r => r.GetByIdAsync(venue.Id)).ReturnsAsync(venue);
                eventRepo.Setup(r => r.CreateAsync(It.IsAny<Event>()))
                         .ReturnsAsync((Event e) => e);

                var result = sut.CreateAsync(request).GetAwaiter().GetResult();

                // Invariant: AvailableSeats == TotalSeats on creation
                return result.AvailableSeats == result.TotalSeats
                    && !result.IsSoldOut
                    && result.VenueId != Guid.Empty;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 8: Filter correctness
// Validates: Requirements 2.4
// ─────────────────────────────────────────────────────────────────────────────

public class FilterCorrectnessPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property FilterByCategory_AllResultsMatchCategory()
    {
        return Prop.ForAll(
            CatalogGenerators.EventsWithCategory().ToArbitrary(),
            tuple =>
            {
                var (events, category) = tuple;
                var (sut, eventRepo, _, cache) = EventServiceFactory.Create();

                var filter = new EventFilter { Category = category, Page = 1, PageSize = 50 };
                var pagedEvents = new PagedResult<Event>(events, events.Count, 1, 50);

                cache.Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>()))
                     .ReturnsAsync((PagedResult<EventDto>?)null);
                eventRepo.Setup(r => r.GetFilteredAsync(filter)).ReturnsAsync(pagedEvents);

                var result = sut.GetFilteredAsync(filter).GetAwaiter().GetResult();

                // Every returned event must match the category filter
                return result.Items.All(e => e.Category == category);
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property FilterByMinSeats_AllResultsHaveEnoughSeats()
    {
        return Prop.ForAll(
            Gen.Choose(1, 100).ToArbitrary(),
            minSeats =>
            {
                var (sut, eventRepo, _, cache) = EventServiceFactory.Create();

                // Generate events that all have >= minSeats available
                var events = Enumerable.Range(0, 5).Select(_ =>
                {
                    var venue = CatalogGenerators.ValidVenue().Sample(0, 1).First();
                    var ev = CatalogGenerators.ValidEvent(venue.Id).Sample(0, 1).First();
                    ev.AvailableSeats = minSeats + new System.Random().Next(0, 50);
                    return ev;
                }).ToList();

                var filter = new EventFilter { MinAvailableSeats = minSeats, Page = 1, PageSize = 50 };
                var pagedEvents = new PagedResult<Event>(events, events.Count, 1, 50);

                cache.Setup(c => c.GetAsync<PagedResult<EventDto>>(It.IsAny<string>()))
                     .ReturnsAsync((PagedResult<EventDto>?)null);
                eventRepo.Setup(r => r.GetFilteredAsync(filter)).ReturnsAsync(pagedEvents);

                var result = sut.GetFilteredAsync(filter).GetAwaiter().GetResult();

                // Every returned event must have at least minSeats available
                return result.Items.All(e => e.AvailableSeats >= minSeats);
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 9: Cache invalidation on write
// Validates: Requirements 2.7
// ─────────────────────────────────────────────────────────────────────────────

public class CacheInvalidationPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property Update_AlwaysInvalidatesEventAndFilterCache()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidEvent().ToArbitrary(),
            ev =>
            {
                var (sut, eventRepo, _, cache) = EventServiceFactory.Create();

                eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
                eventRepo.Setup(r => r.UpdateAsync(It.IsAny<Event>())).Returns(Task.CompletedTask);

                sut.UpdateAsync(ev.Id, new UpdateEventRequest { Title = "Changed" })
                   .GetAwaiter().GetResult();

                // Both the specific event cache key and the filter pattern must be invalidated
                try
                {
                    cache.Verify(c => c.RemoveAsync($"event:{ev.Id}"), Times.Once);
                    cache.Verify(c => c.RemoveByPatternAsync("events:filter:*"), Times.Once);
                    return true;
                }
                catch
                {
                    return false;
                }
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property Delete_AlwaysInvalidatesEventAndFilterCache()
    {
        return Prop.ForAll(
            CatalogGenerators.ValidEvent().ToArbitrary(),
            ev =>
            {
                var (sut, eventRepo, _, cache) = EventServiceFactory.Create();

                eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
                eventRepo.Setup(r => r.DeleteAsync(ev.Id)).Returns(Task.CompletedTask);

                sut.DeleteAsync(ev.Id).GetAwaiter().GetResult();

                try
                {
                    cache.Verify(c => c.RemoveAsync($"event:{ev.Id}"), Times.Once);
                    cache.Verify(c => c.RemoveByPatternAsync("events:filter:*"), Times.Once);
                    return true;
                }
                catch
                {
                    return false;
                }
            });
    }
}

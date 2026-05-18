// Feature: ticket-booking-system, Property 10: Seat count invariant
// Feature: ticket-booking-system, Property 11: Reserve then cancel restores seat count
// Feature: ticket-booking-system, Property 12: Sold-out invariant

using CatalogService.Application.Interfaces;
using CatalogService.Application.Services;
using FsCheck;
using FsCheck.Xunit;
using MassTransit;
using Moq;
using TicketBooking.Contracts;
using DomainEvent = CatalogService.Domain.Entities.Event;

namespace CatalogService.Tests.Property;

// ─────────────────────────────────────────────────────────────────────────────
// Generators
// ─────────────────────────────────────────────────────────────────────────────

public static class InventoryGenerators
{
    /// <summary>Generates an event with totalSeats in [1,500] and availableSeats in [0,totalSeats].</summary>
    public static Gen<DomainEvent> EventWithSeats() =>
        from total in Gen.Choose(1, 500)
        from available in Gen.Choose(0, total)
        select new DomainEvent
        {
            Id = Guid.NewGuid(),
            Title = "Test Event",
            TotalSeats = total,
            AvailableSeats = available,
            IsSoldOut = available == 0,
            VenueId = Guid.NewGuid(),
            Venue = null!
        };

    /// <summary>Generates (event, quantity) where quantity is in [1, availableSeats].</summary>
    public static Gen<(DomainEvent Event, int Quantity)> EventWithValidReservation() =>
        from ev in EventWithSeats().Where(e => e.AvailableSeats > 0)
        from qty in Gen.Choose(1, ev.AvailableSeats)
        select (ev, qty);
}

// ─────────────────────────────────────────────────────────────────────────────
// Shared factory
// ─────────────────────────────────────────────────────────────────────────────

internal static class InventoryServiceFactory
{
    public static (InventoryService Sut, Mock<IEventRepository> EventRepo, Mock<IPublishEndpoint> Publisher)
        Create(DomainEvent ev)
    {
        var eventRepo = new Mock<IEventRepository>();
        var cache = new Mock<ICacheService>();
        var publisher = new Mock<IPublishEndpoint>();

        eventRepo.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);
        eventRepo.Setup(r => r.UpdateAsync(It.IsAny<DomainEvent>())).Returns(Task.CompletedTask);
        cache.Setup(c => c.RemoveAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        cache.Setup(c => c.RemoveByPatternAsync(It.IsAny<string>())).Returns(Task.CompletedTask);

        var sut = new InventoryService(eventRepo.Object, cache.Object, publisher.Object);
        return (sut, eventRepo, publisher);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 10: Seat count invariant
// For any Event at any point in time, AvailableSeats must be >= 0 and <= TotalSeats.
// Validates: Requirements 3.1
// ─────────────────────────────────────────────────────────────────────────────

public class SeatCountInvariantPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property AfterReservation_AvailableSeatsRemainsInBounds()
    {
        return Prop.ForAll(
            InventoryGenerators.EventWithSeats().ToArbitrary(),
            Gen.Choose(1, 500).ToArbitrary(),
            (ev, qty) =>
            {
                var (sut, _, _) = InventoryServiceFactory.Create(ev);
                var originalAvailable = ev.AvailableSeats;

                sut.HandleTicketsReservedAsync(new TicketsReservedEvent(Guid.NewGuid(), ev.Id, qty))
                   .GetAwaiter().GetResult();

                // Invariant: AvailableSeats must always be in [0, TotalSeats]
                return ev.AvailableSeats >= 0 && ev.AvailableSeats <= ev.TotalSeats;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property AfterCancellation_AvailableSeatsRemainsInBounds()
    {
        return Prop.ForAll(
            InventoryGenerators.EventWithSeats().ToArbitrary(),
            Gen.Choose(1, 500).ToArbitrary(),
            (ev, qty) =>
            {
                var (sut, _, _) = InventoryServiceFactory.Create(ev);

                sut.HandleBookingCancelledAsync(new BookingCancelledEvent(Guid.NewGuid(), ev.Id, qty))
                   .GetAwaiter().GetResult();

                // Invariant: AvailableSeats must always be in [0, TotalSeats]
                return ev.AvailableSeats >= 0 && ev.AvailableSeats <= ev.TotalSeats;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 11: Reserve then cancel restores seat count
// For any Event with N available seats, processing TicketsReserved for K seats
// then BookingCancelled for K seats must return AvailableSeats to N.
// Validates: Requirements 3.2, 3.3
// ─────────────────────────────────────────────────────────────────────────────

public class ReserveCancelRoundTripPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property ReserveThenCancel_RestoresOriginalSeatCount()
    {
        return Prop.ForAll(
            InventoryGenerators.EventWithValidReservation().ToArbitrary(),
            tuple =>
            {
                var (ev, qty) = tuple;
                var originalAvailable = ev.AvailableSeats;
                var bookingId = Guid.NewGuid();

                var (sut, _, _) = InventoryServiceFactory.Create(ev);

                // Reserve K seats
                sut.HandleTicketsReservedAsync(new TicketsReservedEvent(bookingId, ev.Id, qty))
                   .GetAwaiter().GetResult();

                // Cancel the same K seats
                sut.HandleBookingCancelledAsync(new BookingCancelledEvent(bookingId, ev.Id, qty))
                   .GetAwaiter().GetResult();

                // AvailableSeats must be restored to original value
                return ev.AvailableSeats == originalAvailable;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 12: Sold-out invariant
// For any Event, IsSoldOut must be true if and only if AvailableSeats == 0.
// Validates: Requirements 3.4
// ─────────────────────────────────────────────────────────────────────────────

public class SoldOutInvariantPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property AfterReservation_SoldOutMatchesZeroSeats()
    {
        return Prop.ForAll(
            InventoryGenerators.EventWithSeats().ToArbitrary(),
            Gen.Choose(1, 500).ToArbitrary(),
            (ev, qty) =>
            {
                var (sut, _, _) = InventoryServiceFactory.Create(ev);

                sut.HandleTicketsReservedAsync(new TicketsReservedEvent(Guid.NewGuid(), ev.Id, qty))
                   .GetAwaiter().GetResult();

                // IsSoldOut must be true iff AvailableSeats == 0
                return ev.IsSoldOut == (ev.AvailableSeats == 0);
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property AfterCancellation_SoldOutMatchesZeroSeats()
    {
        return Prop.ForAll(
            InventoryGenerators.EventWithSeats().ToArbitrary(),
            Gen.Choose(1, 500).ToArbitrary(),
            (ev, qty) =>
            {
                var (sut, _, _) = InventoryServiceFactory.Create(ev);

                sut.HandleBookingCancelledAsync(new BookingCancelledEvent(Guid.NewGuid(), ev.Id, qty))
                   .GetAwaiter().GetResult();

                // IsSoldOut must be true iff AvailableSeats == 0
                return ev.IsSoldOut == (ev.AvailableSeats == 0);
            });
    }
}

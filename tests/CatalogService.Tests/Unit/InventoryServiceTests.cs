using CatalogService.Application.Interfaces;
using CatalogService.Application.Services;
using MassTransit;
using Moq;
using TicketBooking.Contracts;
using Xunit;
using DomainEvent = CatalogService.Domain.Entities.Event;

namespace CatalogService.Tests.Unit;

public class InventoryServiceTests
{
    private readonly Mock<IEventRepository> _eventRepoMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly Mock<IPublishEndpoint> _publishMock = new();
    private readonly InventoryService _sut;

    public InventoryServiceTests()
    {
        _cacheMock.Setup(c => c.RemoveAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        _cacheMock.Setup(c => c.RemoveByPatternAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        _eventRepoMock.Setup(r => r.UpdateAsync(It.IsAny<DomainEvent>())).Returns(Task.CompletedTask);

        _sut = new InventoryService(_eventRepoMock.Object, _cacheMock.Object, _publishMock.Object);
    }

    private static DomainEvent MakeEvent(int totalSeats, int availableSeats) => new()
    {
        Id = Guid.NewGuid(),
        Title = "Test Event",
        TotalSeats = totalSeats,
        AvailableSeats = availableSeats,
        IsSoldOut = availableSeats == 0,
        VenueId = Guid.NewGuid(),
        Venue = null!
    };

    // ── HandleTicketsReservedAsync ────────────────────────────────────────────

    [Fact]
    public async Task HandleTicketsReserved_ValidQuantity_DecrementsAvailableSeats()
    {
        var ev = MakeEvent(totalSeats: 100, availableSeats: 100);
        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        await _sut.HandleTicketsReservedAsync(new TicketsReservedEvent(Guid.NewGuid(), ev.Id, 10));

        Assert.Equal(90, ev.AvailableSeats);
        _eventRepoMock.Verify(r => r.UpdateAsync(ev), Times.Once);
    }

    [Fact]
    public async Task HandleTicketsReserved_ExactlyAllSeats_SetsSoldOut()
    {
        var ev = MakeEvent(totalSeats: 50, availableSeats: 50);
        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        await _sut.HandleTicketsReservedAsync(new TicketsReservedEvent(Guid.NewGuid(), ev.Id, 50));

        Assert.Equal(0, ev.AvailableSeats);
        Assert.True(ev.IsSoldOut);
    }

    [Fact]
    public async Task HandleTicketsReserved_InsufficientSeats_PublishesReservationFailed()
    {
        var ev = MakeEvent(totalSeats: 10, availableSeats: 5);
        var bookingId = Guid.NewGuid();
        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        await _sut.HandleTicketsReservedAsync(new TicketsReservedEvent(bookingId, ev.Id, 10));

        _publishMock.Verify(p => p.Publish(
            It.Is<ReservationFailedEvent>(e => e.BookingId == bookingId && e.EventId == ev.Id),
            It.IsAny<CancellationToken>()), Times.Once);

        // Seats must not be modified
        Assert.Equal(5, ev.AvailableSeats);
        _eventRepoMock.Verify(r => r.UpdateAsync(It.IsAny<DomainEvent>()), Times.Never);
    }

    [Fact]
    public async Task HandleTicketsReserved_EventNotFound_PublishesReservationFailed()
    {
        var bookingId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        _eventRepoMock.Setup(r => r.GetByIdAsync(eventId)).ReturnsAsync((DomainEvent?)null);

        await _sut.HandleTicketsReservedAsync(new TicketsReservedEvent(bookingId, eventId, 1));

        _publishMock.Verify(p => p.Publish(
            It.Is<ReservationFailedEvent>(e => e.BookingId == bookingId && e.EventId == eventId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ── HandleBookingCancelledAsync ───────────────────────────────────────────

    [Fact]
    public async Task HandleBookingCancelled_ValidQuantity_IncrementsAvailableSeats()
    {
        var ev = MakeEvent(totalSeats: 100, availableSeats: 80);
        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        await _sut.HandleBookingCancelledAsync(new BookingCancelledEvent(Guid.NewGuid(), ev.Id, 10));

        Assert.Equal(90, ev.AvailableSeats);
        _eventRepoMock.Verify(r => r.UpdateAsync(ev), Times.Once);
    }

    [Fact]
    public async Task HandleBookingCancelled_WasSoldOut_ClearsSoldOutFlag()
    {
        var ev = MakeEvent(totalSeats: 50, availableSeats: 0);
        _eventRepoMock.Setup(r => r.GetByIdAsync(ev.Id)).ReturnsAsync(ev);

        await _sut.HandleBookingCancelledAsync(new BookingCancelledEvent(Guid.NewGuid(), ev.Id, 5));

        Assert.False(ev.IsSoldOut);
        Assert.Equal(5, ev.AvailableSeats);
    }

    [Fact]
    public async Task HandleBookingCancelled_EventNotFound_DoesNotThrow()
    {
        _eventRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((DomainEvent?)null);

        // Should complete without throwing
        await _sut.HandleBookingCancelledAsync(new BookingCancelledEvent(Guid.NewGuid(), Guid.NewGuid(), 5));

        _eventRepoMock.Verify(r => r.UpdateAsync(It.IsAny<DomainEvent>()), Times.Never);
    }
}

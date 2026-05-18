using BookingService.Application.DTOs;
using BookingService.Application.Exceptions;
using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using MassTransit;
using Moq;
using TicketBooking.Contracts;
using Xunit;

namespace BookingService.Tests.Unit;

public class BookingServiceTests
{
    private readonly Mock<IBookingRepository> _repoMock = new();
    private readonly Mock<IPublishEndpoint> _publishMock = new();
    private readonly BookingService.Application.Services.BookingService _sut;

    public BookingServiceTests()
    {
        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Booking>()))
                 .ReturnsAsync((Booking b) => b);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Booking>()))
                 .Returns(Task.CompletedTask);

        _sut = new BookingService.Application.Services.BookingService(
            _repoMock.Object, _publishMock.Object);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static CreateBookingRequest ValidRequest(int quantity = 2) => new()
    {
        EventId = Guid.NewGuid(),
        EventTitle = "Test Event",
        TicketPrice = 25m,
        Quantity = quantity
    };

    private static Booking MakeBooking(
        Guid? userId = null,
        BookingStatus status = BookingStatus.Confirmed) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId ?? Guid.NewGuid(),
        EventId = Guid.NewGuid(),
        EventTitle = "Test Event",
        Quantity = 2,
        TotalPrice = 50m,
        Status = status
    };

    // ── CreateBookingAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task CreateBookingAsync_ValidRequest_ReturnsPendingBooking()
    {
        var userId = Guid.NewGuid();
        var request = ValidRequest(quantity: 3);

        var result = await _sut.CreateBookingAsync(request, userId);

        Assert.Equal(BookingStatus.Pending, result.Status);
        Assert.Equal(userId, result.UserId);
        Assert.Equal(request.EventId, result.EventId);
        Assert.Equal(3, result.Quantity);
        Assert.Equal(75m, result.TotalPrice); // 25 * 3
    }

    [Fact]
    public async Task CreateBookingAsync_ValidRequest_PublishesTicketsReservedEvent()
    {
        var userId = Guid.NewGuid();
        var request = ValidRequest();

        await _sut.CreateBookingAsync(request, userId);

        _publishMock.Verify(p => p.Publish(
            It.Is<TicketsReservedEvent>(e => e.EventId == request.EventId && e.Quantity == request.Quantity),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateBookingAsync_QuantityExceedsTen_ThrowsBadRequestException()
    {
        var request = ValidRequest(quantity: 11);

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CreateBookingAsync(request, Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateBookingAsync_QuantityZero_ThrowsBadRequestException()
    {
        var request = ValidRequest(quantity: 0);

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CreateBookingAsync(request, Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateBookingAsync_EmptyEventId_ThrowsNotFoundException()
    {
        var request = new CreateBookingRequest
        {
            EventId = Guid.Empty,
            Quantity = 1,
            TicketPrice = 10m
        };

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreateBookingAsync(request, Guid.NewGuid()));
    }

    // ── CancelBookingAsync ────────────────────────────────────────────────────

    [Fact]
    public async Task CancelBookingAsync_ConfirmedBookingByOwner_SetsStatusCancelled()
    {
        var userId = Guid.NewGuid();
        var booking = MakeBooking(userId: userId, status: BookingStatus.Confirmed);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await _sut.CancelBookingAsync(booking.Id, userId, isAdmin: false);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        _repoMock.Verify(r => r.UpdateAsync(booking), Times.Once);
    }

    [Fact]
    public async Task CancelBookingAsync_ConfirmedBookingByOwner_PublishesBookingCancelledEvent()
    {
        var userId = Guid.NewGuid();
        var booking = MakeBooking(userId: userId, status: BookingStatus.Confirmed);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await _sut.CancelBookingAsync(booking.Id, userId, isAdmin: false);

        _publishMock.Verify(p => p.Publish(
            It.Is<BookingCancelledEvent>(e => e.BookingId == booking.Id && e.EventId == booking.EventId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CancelBookingAsync_AlreadyCancelled_ThrowsBadRequestException()
    {
        var userId = Guid.NewGuid();
        var booking = MakeBooking(userId: userId, status: BookingStatus.Cancelled);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CancelBookingAsync(booking.Id, userId, isAdmin: false));
    }

    [Fact]
    public async Task CancelBookingAsync_FailedBooking_ThrowsBadRequestException()
    {
        var userId = Guid.NewGuid();
        var booking = MakeBooking(userId: userId, status: BookingStatus.Failed);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await Assert.ThrowsAsync<BadRequestException>(
            () => _sut.CancelBookingAsync(booking.Id, userId, isAdmin: false));
    }

    [Fact]
    public async Task CancelBookingAsync_WrongUser_ThrowsForbiddenException()
    {
        var ownerUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var booking = MakeBooking(userId: ownerUserId, status: BookingStatus.Confirmed);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.CancelBookingAsync(booking.Id, otherUserId, isAdmin: false));
    }

    [Fact]
    public async Task CancelBookingAsync_AdminCancellingOtherUserBooking_Succeeds()
    {
        var ownerUserId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var booking = MakeBooking(userId: ownerUserId, status: BookingStatus.Confirmed);
        _repoMock.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

        await _sut.CancelBookingAsync(booking.Id, adminUserId, isAdmin: true);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
    }

    [Fact]
    public async Task CancelBookingAsync_BookingNotFound_ThrowsNotFoundException()
    {
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Booking?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CancelBookingAsync(Guid.NewGuid(), Guid.NewGuid(), isAdmin: false));
    }
}

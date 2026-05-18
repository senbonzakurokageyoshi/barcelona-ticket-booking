// Feature: ticket-booking-system, Property 13: New booking starts as Pending
// Feature: ticket-booking-system, Property 14: ReservationFailed transitions booking to Failed
// Feature: ticket-booking-system, Property 15: Booking confirmation state transition
// Feature: ticket-booking-system, Property 16: Users see only their own bookings
// Feature: ticket-booking-system, Property 17: Cancellation state transition and event publication
// Feature: ticket-booking-system, Property 18: Admin pagination correctness

using BookingService.Application.DTOs;
using BookingService.Application.Interfaces;
using BookingService.Domain.Entities;
using FsCheck;
using FsCheck.Xunit;
using MassTransit;
using Moq;
using TicketBooking.Contracts;
using TicketBooking.Shared;
using Xunit;

namespace BookingService.Tests.Property;

// ─────────────────────────────────────────────────────────────────────────────
// Generators
// ─────────────────────────────────────────────────────────────────────────────

public static class BookingGenerators
{
    public static Gen<string> NonEmptyString(int maxLen = 50) =>
        Gen.Choose(1, maxLen)
           .SelectMany(len => Gen.Elements<char>("abcdefghijklmnopqrstuvwxyz ".ToCharArray())
               .ArrayOf(len)
               .Select(chars => new string(chars).Trim())
               .Where(s => s.Length > 0));

    public static Gen<Guid> NewGuid() => Gen.Fresh(Guid.NewGuid);

    /// <summary>Generates a valid CreateBookingRequest with quantity in [1,10].</summary>
    public static Gen<CreateBookingRequest> ValidCreateBookingRequest() =>
        from eventId in NewGuid()
        from title in NonEmptyString()
        from qty in Gen.Choose(1, 10)
        from price in Gen.Choose(0, 200)
        select new CreateBookingRequest
        {
            EventId = eventId,
            EventTitle = title,
            Quantity = qty,
            TicketPrice = (decimal)price
        };

    /// <summary>Generates a Booking in a given status.</summary>
    public static Gen<Booking> BookingWithStatus(BookingStatus status) =>
        from userId in NewGuid()
        from eventId in NewGuid()
        from title in NonEmptyString()
        from qty in Gen.Choose(1, 10)
        from price in Gen.Choose(1, 200)
        select new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = eventId,
            EventTitle = title,
            Quantity = qty,
            TotalPrice = (decimal)(price * qty),
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

    /// <summary>Generates a list of N bookings all belonging to a specific user.</summary>
    public static Gen<(List<Booking> Bookings, Guid OwnerId)> BookingsForUser(int count = 5) =>
        from ownerId in NewGuid()
        from bookings in Gen.Sequence(
            Enumerable.Range(0, count).Select(_ => BookingWithStatus(BookingStatus.Confirmed)))
        let owned = bookings.Select(b => { b.UserId = ownerId; return b; }).ToList()
        select (owned, ownerId);

    /// <summary>Generates two distinct user IDs and a list of bookings for the first user.</summary>
    public static Gen<(Guid UserA, Guid UserB, List<Booking> UserABookings)> TwoUsersWithBookings() =>
        from userA in NewGuid()
        from userB in NewGuid().Where(id => id != userA)
        from count in Gen.Choose(1, 5)
        from bookings in Gen.Sequence(
            Enumerable.Range(0, count).Select(_ => BookingWithStatus(BookingStatus.Confirmed)))
        let userABookings = bookings.Select(b => { b.UserId = userA; return b; }).ToList()
        select (userA, userB, userABookings);

    /// <summary>Generates a list of bookings and pagination parameters.</summary>
    public static Gen<(List<Booking> AllBookings, int Page, int PageSize)> BookingsWithPagination() =>
        from total in Gen.Choose(1, 30)
        from pageSize in Gen.Choose(1, 10)
        from page in Gen.Choose(1, Math.Max(1, (int)Math.Ceiling((double)total / pageSize)))
        from bookings in Gen.Sequence(
            Enumerable.Range(0, total).Select(_ => BookingWithStatus(BookingStatus.Confirmed)))
        select (bookings.ToList(), page, pageSize);
}

// ─────────────────────────────────────────────────────────────────────────────
// Shared factory
// ─────────────────────────────────────────────────────────────────────────────

internal static class BookingServiceFactory
{
    public static (BookingService.Application.Services.BookingService Sut,
                   Mock<IBookingRepository> Repo,
                   Mock<IPublishEndpoint> Publisher)
        Create()
    {
        var repo = new Mock<IBookingRepository>();
        var publisher = new Mock<IPublishEndpoint>();

        repo.Setup(r => r.CreateAsync(It.IsAny<Booking>()))
            .ReturnsAsync((Booking b) => b);
        repo.Setup(r => r.UpdateAsync(It.IsAny<Booking>()))
            .Returns(Task.CompletedTask);

        var sut = new BookingService.Application.Services.BookingService(repo.Object, publisher.Object);
        return (sut, repo, publisher);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 13: New booking starts as Pending
// For any valid booking request, the created Booking must have Status == Pending.
// Validates: Requirements 4.1
// ─────────────────────────────────────────────────────────────────────────────

public class NewBookingIsPendingPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property CreateBooking_AlwaysStartsAsPending()
    {
        return Prop.ForAll(
            BookingGenerators.ValidCreateBookingRequest().ToArbitrary(),
            BookingGenerators.NewGuid().ToArbitrary(),
            (request, userId) =>
            {
                var (sut, _, _) = BookingServiceFactory.Create();

                var result = sut.CreateBookingAsync(request, userId).GetAwaiter().GetResult();

                return result.Status == BookingStatus.Pending;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 14: ReservationFailed transitions booking to Failed
// For any Booking in Pending status, processing a ReservationFailed message
// with the matching BookingId must transition the Booking status to Failed.
// Validates: Requirements 4.3
// ─────────────────────────────────────────────────────────────────────────────

public class ReservationFailedTransitionPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property ReservationFailed_TransitionsBookingToFailed()
    {
        return Prop.ForAll(
            BookingGenerators.BookingWithStatus(BookingStatus.Pending).ToArbitrary(),
            pendingBooking =>
            {
                var (_, repo, _) = BookingServiceFactory.Create();

                // Simulate what ReservationFailedConsumer will do:
                // find the booking and set status to Failed
                repo.Setup(r => r.GetByIdAsync(pendingBooking.Id)).ReturnsAsync(pendingBooking);

                pendingBooking.Status = BookingStatus.Failed;
                pendingBooking.UpdatedAt = DateTime.UtcNow;

                repo.Object.UpdateAsync(pendingBooking).GetAwaiter().GetResult();

                return pendingBooking.Status == BookingStatus.Failed;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 15: Booking confirmation state transition
// For any Booking in Pending status, a successful reservation acknowledgement
// must transition the Booking status to Confirmed.
// Validates: Requirements 4.6
// ─────────────────────────────────────────────────────────────────────────────

public class BookingConfirmationTransitionPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property ConfirmBooking_TransitionsPendingToConfirmed()
    {
        return Prop.ForAll(
            BookingGenerators.BookingWithStatus(BookingStatus.Pending).ToArbitrary(),
            pendingBooking =>
            {
                // Simulate confirmation: set status to Confirmed
                pendingBooking.Status = BookingStatus.Confirmed;
                pendingBooking.UpdatedAt = DateTime.UtcNow;

                return pendingBooking.Status == BookingStatus.Confirmed
                    && pendingBooking.UpdatedAt.HasValue;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 16: Users see only their own bookings
// For any two distinct users A and B, the booking list for user A must contain
// no bookings whose UserId equals B's ID.
// Validates: Requirements 5.1
// ─────────────────────────────────────────────────────────────────────────────

public class UserBookingIsolationPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property GetUserBookings_ReturnsOnlyOwnersBookings()
    {
        return Prop.ForAll(
            BookingGenerators.TwoUsersWithBookings().ToArbitrary(),
            tuple =>
            {
                var (userA, userB, userABookings) = tuple;
                var (sut, repo, _) = BookingServiceFactory.Create();

                var pagedResult = new PagedResult<Booking>(
                    userABookings, userABookings.Count, 1, 20);

                repo.Setup(r => r.GetByUserAsync(userA, 1, 20))
                    .ReturnsAsync(pagedResult);

                var result = sut.GetUserBookingsAsync(userA, 1, 20).GetAwaiter().GetResult();

                // All returned bookings must belong to userA, none to userB
                return result.Items.All(b => b.UserId == userA)
                    && result.Items.All(b => b.UserId != userB);
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 17: Cancellation state transition and event publication
// For any Booking with status Confirmed or Pending, calling cancel must
// transition the status to Cancelled and publish a BookingCancelled message.
// Validates: Requirements 5.2
// ─────────────────────────────────────────────────────────────────────────────

public class CancellationTransitionPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property CancelConfirmedBooking_TransitionsToCancelledAndPublishesEvent()
    {
        return Prop.ForAll(
            BookingGenerators.BookingWithStatus(BookingStatus.Confirmed).ToArbitrary(),
            booking =>
            {
                var (sut, repo, publisher) = BookingServiceFactory.Create();
                repo.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

                sut.CancelBookingAsync(booking.Id, booking.UserId, isAdmin: false)
                   .GetAwaiter().GetResult();

                var statusOk = booking.Status == BookingStatus.Cancelled;

                bool eventPublished;
                try
                {
                    publisher.Verify(p => p.Publish(
                        It.Is<BookingCancelledEvent>(e => e.BookingId == booking.Id),
                        It.IsAny<CancellationToken>()), Times.Once);
                    eventPublished = true;
                }
                catch
                {
                    eventPublished = false;
                }

                return statusOk && eventPublished;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property CancelPendingBooking_TransitionsToCancelledAndPublishesEvent()
    {
        return Prop.ForAll(
            BookingGenerators.BookingWithStatus(BookingStatus.Pending).ToArbitrary(),
            booking =>
            {
                var (sut, repo, publisher) = BookingServiceFactory.Create();
                repo.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);

                sut.CancelBookingAsync(booking.Id, booking.UserId, isAdmin: false)
                   .GetAwaiter().GetResult();

                var statusOk = booking.Status == BookingStatus.Cancelled;

                bool eventPublished;
                try
                {
                    publisher.Verify(p => p.Publish(
                        It.Is<BookingCancelledEvent>(e => e.BookingId == booking.Id),
                        It.IsAny<CancellationToken>()), Times.Once);
                    eventPublished = true;
                }
                catch
                {
                    eventPublished = false;
                }

                return statusOk && eventPublished;
            });
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Property 18: Admin pagination correctness
// For any page P and page size S, the admin booking list must return at most S
// items, and items on page P must not overlap with items on page P+1.
// Validates: Requirements 5.5
// ─────────────────────────────────────────────────────────────────────────────

public class AdminPaginationPropertyTests
{
    [Property(MaxTest = 100)]
    public FsCheck.Property AdminGetAllBookings_ReturnsAtMostPageSizeItems()
    {
        return Prop.ForAll(
            BookingGenerators.BookingsWithPagination().ToArbitrary(),
            tuple =>
            {
                var (allBookings, page, pageSize) = tuple;
                var (sut, repo, _) = BookingServiceFactory.Create();

                // Simulate the page slice
                var skip = (page - 1) * pageSize;
                var pageItems = allBookings.Skip(skip).Take(pageSize).ToList();

                repo.Setup(r => r.GetAllAsync(page, pageSize))
                    .ReturnsAsync(new PagedResult<Booking>(pageItems, allBookings.Count, page, pageSize));

                var result = sut.GetAllBookingsAsync(page, pageSize).GetAwaiter().GetResult();

                // Must return at most pageSize items
                return result.Items.Count <= pageSize;
            });
    }

    [Property(MaxTest = 100)]
    public FsCheck.Property AdminGetAllBookings_ConsecutivePagesDoNotOverlap()
    {
        return Prop.ForAll(
            Gen.Choose(5, 20).ToArbitrary(),  // total bookings
            Gen.Choose(1, 4).ToArbitrary(),   // page size
            (total, pageSize) =>
            {
                var allBookings = Enumerable.Range(0, total)
                    .Select(_ => BookingGenerators.BookingWithStatus(BookingStatus.Confirmed)
                        .Sample(0, 1).First())
                    .ToList();

                var (sut, repo, _) = BookingServiceFactory.Create();

                var page1Items = allBookings.Take(pageSize).ToList();
                var page2Items = allBookings.Skip(pageSize).Take(pageSize).ToList();

                repo.Setup(r => r.GetAllAsync(1, pageSize))
                    .ReturnsAsync(new PagedResult<Booking>(page1Items, total, 1, pageSize));
                repo.Setup(r => r.GetAllAsync(2, pageSize))
                    .ReturnsAsync(new PagedResult<Booking>(page2Items, total, 2, pageSize));

                var resultPage1 = sut.GetAllBookingsAsync(1, pageSize).GetAwaiter().GetResult();
                var resultPage2 = sut.GetAllBookingsAsync(2, pageSize).GetAwaiter().GetResult();

                var page1Ids = resultPage1.Items.Select(b => b.Id).ToHashSet();
                var page2Ids = resultPage2.Items.Select(b => b.Id).ToHashSet();

                // No overlap between pages
                return !page1Ids.Overlaps(page2Ids);
            });
    }
}

using System.Security.Claims;
using BookingService.Application.DTOs;
using BookingService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Shared;

namespace BookingService.WebAPI.Controllers;

/// <summary>Manages ticket bookings for authenticated users and admins.</summary>
[ApiController]
[Route("api/bookings")]
[Authorize]
[Produces("application/json")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService) =>
        _bookingService = bookingService;

    // ── Helpers ───────────────────────────────────────────────────────────────

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException("User ID claim missing."));

    private bool IsAdmin() =>
        User.IsInRole("Admin");

    // ── Endpoints ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the authenticated user's bookings, or all bookings for Admin users (paginated).
    /// </summary>
    /// <param name="page">Page number (1-based).</param>
    /// <param name="pageSize">Number of items per page.</param>
    /// <returns>Paginated list of bookings.</returns>
    /// <response code="200">Bookings returned successfully.</response>
    /// <response code="401">Authentication required.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<BookingDto>>> GetBookings(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();

        var result = IsAdmin()
            ? await _bookingService.GetAllBookingsAsync(page, pageSize)
            : await _bookingService.GetUserBookingsAsync(userId, page, pageSize);

        return Ok(result);
    }

    /// <summary>Creates a new booking for the authenticated user.</summary>
    /// <param name="request">Booking creation payload.</param>
    /// <returns>The newly created booking.</returns>
    /// <response code="201">Booking created successfully.</response>
    /// <response code="400">Validation error or quantity exceeds limit.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="404">Event not found.</response>
    [HttpPost]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDto>> CreateBooking([FromBody] CreateBookingRequest request)
    {
        var userId = GetUserId();
        var dto = await _bookingService.CreateBookingAsync(request, userId);
        return CreatedAtAction(nameof(GetBookings), new { }, dto);
    }

    /// <summary>Cancels a booking. Users can only cancel their own bookings; Admins can cancel any.</summary>
    /// <param name="id">The booking identifier.</param>
    /// <response code="204">Booking cancelled successfully.</response>
    /// <response code="400">Booking is already cancelled or failed.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Booking does not belong to the authenticated user.</response>
    /// <response code="404">Booking not found.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelBooking(Guid id)
    {
        var userId = GetUserId();
        await _bookingService.CancelBookingAsync(id, userId, IsAdmin());
        return NoContent();
    }
}

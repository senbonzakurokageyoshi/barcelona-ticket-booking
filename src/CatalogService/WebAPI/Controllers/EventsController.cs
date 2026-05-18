using CatalogService.Application.DTOs;
using CatalogService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Shared;

namespace CatalogService.WebAPI.Controllers;

/// <summary>Manages event catalog entries.</summary>
[ApiController]
[Route("api/events")]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService) => _eventService = eventService;

    /// <summary>Returns a filtered, paginated list of events.</summary>
    /// <param name="filter">Filter and pagination parameters.</param>
    /// <returns>Paginated list of events matching the filter.</returns>
    /// <response code="200">Events returned successfully.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<EventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<EventDto>>> GetEvents([FromQuery] EventFilter filter)
    {
        var result = await _eventService.GetFilteredAsync(filter);
        return Ok(result);
    }

    /// <summary>Returns a single event by ID.</summary>
    /// <param name="id">The event identifier.</param>
    /// <returns>The event with the specified ID.</returns>
    /// <response code="200">Event found and returned.</response>
    /// <response code="404">Event not found.</response>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> GetEvent(Guid id)
    {
        var dto = await _eventService.GetByIdAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Creates a new event. Requires Admin role.</summary>
    /// <param name="request">Event creation payload.</param>
    /// <returns>The newly created event.</returns>
    /// <response code="201">Event created successfully.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EventDto>> CreateEvent([FromBody] CreateEventRequest request)
    {
        var dto = await _eventService.CreateAsync(request);
        return CreatedAtAction(nameof(GetEvent), new { id = dto.Id }, dto);
    }

    /// <summary>Updates an existing event. Requires Admin role.</summary>
    /// <param name="id">The event identifier.</param>
    /// <param name="request">Fields to update.</param>
    /// <returns>The updated event.</returns>
    /// <response code="200">Event updated successfully.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    /// <response code="404">Event not found.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(EventDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventDto>> UpdateEvent(Guid id, [FromBody] UpdateEventRequest request)
    {
        var dto = await _eventService.UpdateAsync(id, request);
        return Ok(dto);
    }

    /// <summary>Deletes an event. Requires Admin role.</summary>
    /// <param name="id">The event identifier.</param>
    /// <response code="204">Event deleted successfully.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    /// <response code="404">Event not found.</response>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEvent(Guid id)
    {
        await _eventService.DeleteAsync(id);
        return NoContent();
    }
}

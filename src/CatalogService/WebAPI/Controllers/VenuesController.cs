using CatalogService.Application.DTOs;
using CatalogService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Shared;

namespace CatalogService.WebAPI.Controllers;

/// <summary>Manages venue catalog entries.</summary>
[ApiController]
[Route("api/venues")]
[Produces("application/json")]
public class VenuesController : ControllerBase
{
    private readonly IVenueService _venueService;

    public VenuesController(IVenueService venueService) => _venueService = venueService;

    /// <summary>Returns a paginated list of all venues.</summary>
    /// <param name="page">Page number (default: 1).</param>
    /// <param name="pageSize">Items per page (default: 20).</param>
    /// <returns>Paginated list of venues.</returns>
    /// <response code="200">Venues returned successfully.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<VenueDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<VenueDto>>> GetVenues(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _venueService.GetAllAsync(page, pageSize);
        return Ok(result);
    }

    /// <summary>Returns a single venue by ID.</summary>
    /// <param name="id">The venue identifier.</param>
    /// <returns>The venue with the specified ID.</returns>
    /// <response code="200">Venue found and returned.</response>
    /// <response code="404">Venue not found.</response>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VenueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VenueDto>> GetVenue(Guid id)
    {
        var dto = await _venueService.GetByIdAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Creates a new venue. Requires Admin role.</summary>
    /// <param name="request">Venue creation payload.</param>
    /// <returns>The newly created venue.</returns>
    /// <response code="201">Venue created successfully.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(VenueDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<VenueDto>> CreateVenue([FromBody] CreateVenueRequest request)
    {
        var dto = await _venueService.CreateAsync(request);
        return CreatedAtAction(nameof(GetVenue), new { id = dto.Id }, dto);
    }

    /// <summary>Updates an existing venue. Requires Admin role.</summary>
    /// <param name="id">The venue identifier.</param>
    /// <param name="request">Fields to update.</param>
    /// <returns>The updated venue.</returns>
    /// <response code="200">Venue updated successfully.</response>
    /// <response code="400">Validation error.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    /// <response code="404">Venue not found.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(VenueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VenueDto>> UpdateVenue(Guid id, [FromBody] UpdateVenueRequest request)
    {
        var dto = await _venueService.UpdateAsync(id, request);
        return Ok(dto);
    }

    /// <summary>Deletes a venue. Requires Admin role.</summary>
    /// <param name="id">The venue identifier.</param>
    /// <response code="204">Venue deleted successfully.</response>
    /// <response code="401">Authentication required.</response>
    /// <response code="403">Admin role required.</response>
    /// <response code="404">Venue not found.</response>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteVenue(Guid id)
    {
        await _venueService.DeleteAsync(id);
        return NoContent();
    }
}

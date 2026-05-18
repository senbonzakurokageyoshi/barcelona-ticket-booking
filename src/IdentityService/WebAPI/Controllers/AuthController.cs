using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Shared;

namespace IdentityService.WebAPI.Controllers;

/// <summary>Handles user registration, login, and token refresh.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Register a new user account.</summary>
    /// <param name="request">Registration payload containing email, password, first name, and last name.</param>
    /// <returns>JWT access token and refresh token on success.</returns>
    /// <response code="200">Registration successful; returns tokens.</response>
    /// <response code="400">Validation error — missing or invalid fields.</response>
    /// <response code="409">Email address is already registered.</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResult>> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        return Ok(result);
    }

    /// <summary>Authenticate with email and password.</summary>
    /// <param name="request">Login payload containing email and password.</param>
    /// <returns>JWT access token and refresh token on success.</returns>
    /// <response code="200">Login successful; returns tokens.</response>
    /// <response code="401">Invalid credentials.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResult>> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(result);
    }

    /// <summary>Exchange a refresh token for a new access token.</summary>
    /// <param name="refreshToken">The opaque refresh token string.</param>
    /// <returns>New JWT access token and refresh token.</returns>
    /// <response code="200">Token refreshed successfully.</response>
    /// <response code="401">Refresh token is invalid or expired.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResult>> Refresh([FromBody] string refreshToken)
    {
        var result = await _authService.RefreshAsync(refreshToken);
        return Ok(result);
    }
}

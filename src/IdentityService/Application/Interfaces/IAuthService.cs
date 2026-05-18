using IdentityService.Application.DTOs;
using TicketBooking.Shared;

namespace IdentityService.Application.Interfaces;

/// <summary>Handles user registration, login, and token refresh.</summary>
public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request);
    Task<AuthResult> LoginAsync(LoginRequest request);
    Task<AuthResult> RefreshAsync(string refreshToken);
}

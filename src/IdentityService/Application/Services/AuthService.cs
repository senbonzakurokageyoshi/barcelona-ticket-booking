using IdentityService.Application.DTOs;
using IdentityService.Application.Exceptions;
using IdentityService.Application.Interfaces;
using IdentityService.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using TicketBooking.Shared;

namespace IdentityService.Application.Services;

/// <summary>Implements registration, login, and token refresh logic.</summary>
public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;

    public AuthService(UserManager<ApplicationUser> userManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
    }

    /// <inheritdoc/>
    public async Task<AuthResult> RegisterAsync(RegisterRequest request)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            throw new ConflictException($"Email '{request.Email}' is already registered.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Registration failed: {errors}");
        }

        var userCount = _userManager.Users.Count();
        var role = userCount == 1 ? "Admin" : "User";
        await _userManager.AddToRoleAsync(user, role);

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
        await _userManager.UpdateAsync(user);

        return new AuthResult(accessToken, refreshToken, DateTime.UtcNow.AddHours(1));
    }

    /// <inheritdoc/>
    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email)
            ?? throw new UnauthorizedException("Invalid email or password.");

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
            throw new UnauthorizedException("Invalid email or password.");

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _tokenService.GenerateAccessToken(user, roles);
        var refreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshTokens.Add(new RefreshToken
        {
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
        await _userManager.UpdateAsync(user);

        return new AuthResult(accessToken, refreshToken, DateTime.UtcNow.AddHours(1));
    }

    /// <inheritdoc/>
    public async Task<AuthResult> RefreshAsync(string refreshToken)
    {
        var principal = _tokenService.GetPrincipalFromExpiredToken(refreshToken)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        var email = principal.Identity?.Name
            ?? throw new UnauthorizedException("Invalid refresh token.");

        var user = await _userManager.FindByEmailAsync(email)
            ?? throw new UnauthorizedException("User not found.");

        var storedToken = user.RefreshTokens
            .FirstOrDefault(t => t.Token == refreshToken && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
            ?? throw new UnauthorizedException("Refresh token is invalid or expired.");

        storedToken.IsRevoked = true;

        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _tokenService.GenerateAccessToken(user, roles);
        var newRefreshToken = _tokenService.GenerateRefreshToken();

        user.RefreshTokens.Add(new RefreshToken
        {
            Token = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        });
        await _userManager.UpdateAsync(user);

        return new AuthResult(newAccessToken, newRefreshToken, DateTime.UtcNow.AddHours(1));
    }
}

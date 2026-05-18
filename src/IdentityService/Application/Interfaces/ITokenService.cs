using System.Security.Claims;
using IdentityService.Domain.Entities;

namespace IdentityService.Application.Interfaces;

/// <summary>Generates and validates JWT access tokens and refresh tokens.</summary>
public interface ITokenService
{
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}

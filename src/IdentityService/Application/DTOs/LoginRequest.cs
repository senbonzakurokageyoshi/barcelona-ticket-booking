namespace IdentityService.Application.DTOs;

/// <summary>Payload for the POST /api/auth/login endpoint.</summary>
public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

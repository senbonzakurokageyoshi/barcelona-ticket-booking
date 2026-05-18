namespace IdentityService.Domain.Entities;

/// <summary>Persisted refresh token linked to an ApplicationUser.</summary>
public class RefreshToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
}

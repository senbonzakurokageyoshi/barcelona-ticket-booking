using Microsoft.AspNetCore.Identity;

namespace IdentityService.Domain.Entities;

/// <summary>Extended ASP.NET Identity user with profile fields.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

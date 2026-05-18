namespace TicketBooking.Shared;

/// <summary>Returned by the Identity Service after a successful register or login.</summary>
public record AuthResult(string AccessToken, string RefreshToken, DateTime ExpiresAt);

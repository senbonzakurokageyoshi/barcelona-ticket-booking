namespace IdentityService.Application.Exceptions;

/// <summary>Thrown when credentials are invalid (HTTP 401).</summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}

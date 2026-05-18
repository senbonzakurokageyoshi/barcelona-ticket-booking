namespace IdentityService.Application.Exceptions;

/// <summary>Thrown when a resource already exists (HTTP 409).</summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

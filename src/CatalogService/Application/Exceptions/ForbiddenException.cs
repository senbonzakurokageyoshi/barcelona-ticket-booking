namespace CatalogService.Application.Exceptions;

/// <summary>Thrown when a user lacks permission to perform an operation.</summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

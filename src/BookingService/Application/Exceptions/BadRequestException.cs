namespace BookingService.Application.Exceptions;

/// <summary>Thrown when a request is invalid due to business rule violations.</summary>
public class BadRequestException : Exception
{
    public BadRequestException(string message) : base(message) { }
}

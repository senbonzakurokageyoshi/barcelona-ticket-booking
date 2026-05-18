using System.Net;
using System.Text.Json;
using IdentityService.Application.Exceptions;

namespace IdentityService.WebAPI.Middleware;

/// <summary>
/// Global exception handler that maps domain exceptions to RFC 7807 Problem Details responses.
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            ConflictException     => (HttpStatusCode.Conflict, "Conflict"),
            UnauthorizedException => (HttpStatusCode.Unauthorized, "Unauthorized"),
            ArgumentException     => (HttpStatusCode.BadRequest, "Bad Request"),
            _                     => (HttpStatusCode.InternalServerError, "Internal Server Error")
        };

        var problem = new
        {
            type = $"https://tools.ietf.org/html/rfc7231#section-6.{(int)status}",
            title,
            status = (int)status,
            detail = exception.Message,
            traceId = context.TraceIdentifier
        };

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)status;

        return context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}

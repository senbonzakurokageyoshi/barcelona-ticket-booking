using System.Net;
using System.Text.Json;

namespace ApiGateway.Middleware;

public class GatewayExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GatewayExceptionMiddleware> _logger;

    public GatewayExceptionMiddleware(RequestDelegate next, ILogger<GatewayExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);

            // YARP sets 502 Bad Gateway when the destination is unreachable;
            // we normalise that to 503 Service Unavailable per requirement 6.3.
            if (context.Response.StatusCode == StatusCodes.Status502BadGateway
                && !context.Response.HasStarted)
            {
                await WriteServiceUnavailable(context, "One or more downstream services are currently unavailable.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception in API Gateway");

            if (!context.Response.HasStarted)
                await WriteServiceUnavailable(context, "An unexpected error occurred in the gateway.");
        }
    }

    private static async Task WriteServiceUnavailable(HttpContext context, string detail)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.ContentType = "application/problem+json";

        var problem = new
        {
            type = "https://tools.ietf.org/html/rfc7231#section-6.6.4",
            title = "Service Unavailable",
            status = 503,
            detail,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}

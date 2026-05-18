namespace TicketBooking.Shared;

/// <summary>RFC 7807 problem-details error envelope returned by all services.</summary>
public class ApiError
{
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public int Status { get; init; }
    public string Detail { get; init; } = string.Empty;
    public string? TraceId { get; init; }

    public ApiError() { }

    public ApiError(string type, string title, int status, string detail, string? traceId = null)
    {
        Type = type;
        Title = title;
        Status = status;
        Detail = detail;
        TraceId = traceId;
    }
}

using System.Text.Json;

namespace Stocks.QtySync.Gomag.Responses;

/// <summary>
/// Error envelope used by Gomag. It can arrive with an HTTP 200 status.
/// </summary>
public class GomagErrorResponse
{
    /// <summary>Gomag result code. 200 means the request was processed.</summary>
    public string? Error { get; set; }

    public string? Status { get; set; }

    /// <summary>Sent by Gomag as either a single string or a list.</summary>
    public List<string> Message { get; set; } = [];

    /// <summary>Echo of the rejected data. Its shape depends on the call.</summary>
    public JsonElement? Data { get; set; }
}

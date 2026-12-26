namespace Stocks.Domain.Models;

/// <summary>The outcome of one nightly stock update sent to the Gomag shop.</summary>
public class StockSyncRun
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Text meant for people. The first line is a summary; when something failed, the details follow on the next lines.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

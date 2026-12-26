namespace Stocks.QtySync.Gomag.Requests;

/// <summary>Filters for listing orders. All are optional.</summary>
public record ListOrdersRequest
{
    /// <summary>Order date.</summary>
    public DateOnly? Date { get; init; }

    /// <summary>Order number.</summary>
    public string? Number { get; init; }

    /// <summary>Orders sent after this date.</summary>
    public DateOnly? StartDate { get; init; }

    /// <summary>Orders sent before this date.</summary>
    public DateOnly? EndDate { get; init; }

    /// <summary>Order status id.</summary>
    public string? StatusIds { get; init; }

    public string? CustomerId { get; init; }

    /// <summary>Filter by last modification date.</summary>
    public DateOnly? Updated { get; init; }

    public string? AwbNumber { get; init; }
    public int? Page { get; init; }
}

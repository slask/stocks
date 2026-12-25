namespace Stocks.QtySync.Gomag.Requests;

/// <summary>Filters for listing products. All are optional.</summary>
public record ListProductsRequest
{
    /// <summary>Internal product id.</summary>
    public string? Id { get; init; }

    public string? Sku { get; init; }
    public string? CategoryId { get; init; }

    /// <summary>Include the product variations.</summary>
    public bool? AddVersions { get; init; }

    /// <summary>Filter by last modification date.</summary>
    public DateOnly? Updated { get; init; }

    public int? Page { get; init; }
    public bool? IncludeFiles { get; init; }
    public bool? IncludeVideos { get; init; }
    public string? BrandId { get; init; }

    /// <summary>Promotional tag key, for example new, recommended or special.</summary>
    public string? PromoTag { get; init; }

    /// <summary>Page size, 1 to 100.</summary>
    public int? Limit { get; init; }

    /// <summary>Language to query, for example ro, en or hu.</summary>
    public string? View { get; init; }
}

using System.Text.Json.Serialization;
using Stocks.QtySync.Gomag.Serialization;

namespace Stocks.QtySync.Gomag.Requests;

public record UpdatePriceAndStockRequest
{
    public required IReadOnlyList<ProductInventoryRequest> Products { get; init; }
}

/// <summary>Changes for one product. Properties left null are not sent.</summary>
public record ProductInventoryRequest
{
    public string? Sku { get; init; }

    /// <summary>Identifies the product only when no SKU is used.</summary>
    public string? Ean { get; init; }

    /// <summary>Full price.</summary>
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? Price { get; init; }

    /// <summary>Discounted price.</summary>
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? SpecialPrice { get; init; }

    public string? Currency { get; init; }

    /// <summary>VAT percentage, for example 19.</summary>
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? Vat { get; init; }

    /// <summary>Whether the prices include VAT.</summary>
    [JsonConverter(typeof(NumericBoolConverter))]
    public bool? PriceWithVat { get; init; }

    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? Stock { get; init; }

    /// <summary>
    /// Stock top-up ("Completare stoc"). The documentation does not say whether this is a quantity or a flag.
    /// A non-zero value makes the call unsafe to repeat, so it is only retried when rate limited.
    /// </summary>
    public int? AddStock { get; init; }

    /// <summary>See <see cref="StockStatuses"/>.</summary>
    public string? StockStatus { get; init; }

    /// <summary>Whether Gomag manages the stock automatically.</summary>
    [JsonConverter(typeof(NumericBoolConverter))]
    public bool? StockManagement { get; init; }

    [JsonPropertyName("EAV")]
    public ProductDeliveryTimeRequest? Eav { get; init; }
}

public record ProductDeliveryTimeRequest
{
    /// <summary>Free text, a yyyy-MM-dd date or a number of days, depending on <see cref="DeliveryTimeType"/>.</summary>
    [JsonPropertyName("delivery_time")]
    public required string DeliveryTime { get; init; }

    /// <summary>text, date or days.</summary>
    public required string DeliveryTimeType { get; init; }
}

public static class StockStatuses
{
    public const string InStock = "instock";
    public const string NotInStock = "notinstock";
    public const string Order = "order";
    public const string Preorder = "preorder";
}

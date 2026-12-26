using System.Text.Json.Serialization;
using Stocks.QtySync.Gomag.Serialization;

namespace Stocks.QtySync.Gomag.Responses;

public class UpdatePriceAndStockResponse
{
    public string? Error { get; set; }
    public string? Status { get; set; }
    public string? Message { get; set; }

    /// <summary>
    /// One entry per submitted product. A successful call can still contain failed items, so check each one.
    /// </summary>
    [JsonPropertyName("data")]
    [JsonConverter(typeof(InventoryItemsConverter))]
    public List<InventoryItemResponse> Items { get; set; } = [];
}

public class InventoryItemResponse
{
    public string? Sku { get; set; }
    public string? Ean { get; set; }

    /// <summary>200 when the item was updated, otherwise an error code such as 404.</summary>
    public string? Status { get; set; }

    public string? ErrorMessage { get; set; }

    [JsonIgnore]
    public bool IsSuccess => Status == "200";
}

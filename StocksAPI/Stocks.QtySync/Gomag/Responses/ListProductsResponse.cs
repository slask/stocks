using System.Text.Json.Serialization;
using Stocks.QtySync.Gomag.Serialization;

namespace Stocks.QtySync.Gomag.Responses;

public class ListProductsResponse
{
    public int? Total { get; set; }
    public int? Page { get; set; }
    public int? Pages { get; set; }

    /// <summary>Sent by Gomag as an object keyed by product id.</summary>
    [JsonConverter(typeof(KeyedListConverter<ProductResponse>))]
    public List<ProductResponse> Products { get; set; } = [];
}

public class ProductResponse
{
    public string? Id { get; set; }
    public string? Sku { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }

    [JsonPropertyName("short_description")]
    public string? ShortDescription { get; set; }

    public string? Url { get; set; }

    [JsonPropertyName("canonical_url")]
    public string? CanonicalUrl { get; set; }

    public string? Brand { get; set; }

    /// <summary>One entry per category branch, each listing the path from the root category down.</summary>
    [JsonConverter(typeof(KeyedListConverter<List<ProductCategoryResponse>>))]
    public List<List<ProductCategoryResponse>> Categories { get; set; } = [];

    /// <summary>Weight in kg.</summary>
    public decimal? Weight { get; set; }

    public bool? Enabled { get; set; }

    [JsonPropertyName("parent")]
    public string? ParentId { get; set; }

    [JsonPropertyName("parent_sku")]
    public string? ParentSku { get; set; }

    [JsonPropertyName("group_key")]
    public string? GroupKey { get; set; }

    public bool? StockManagement { get; set; }
    public decimal? Stock { get; set; }

    /// <summary>The documentation names this "stockStatus" but the sample responses use "stock_status".</summary>
    [JsonPropertyName("stock_status")]
    public string? StockStatus { get; set; }

    [JsonInclude, JsonPropertyName("stockStatus")]
    private string? DocumentedStockStatus { set => StockStatus ??= value; }

    [JsonPropertyName("base_price")]
    public decimal? BasePrice { get; set; }

    /// <summary>Selling price, after markups and discounts.</summary>
    public decimal? Price { get; set; }

    [JsonPropertyName("vat_included")]
    public bool? VatIncluded { get; set; }

    public decimal? Vat { get; set; }
    public string? Currency { get; set; }
    public decimal? Ecotax { get; set; }

    /// <summary>Unit of measure.</summary>
    public string? Um { get; set; }

    [JsonPropertyName("html_title")]
    public string? HtmlTitle { get; set; }

    [JsonPropertyName("html_description")]
    public string? HtmlDescription { get; set; }

    public string? CustomSearchKeys { get; set; }
    public string? FeedDescription { get; set; }
    public bool? AllowOrdersWhenOutOfStock { get; set; }

    [JsonConverter(typeof(KeyedListConverter<ProductAttributeResponse>))]
    public List<ProductAttributeResponse> Attributes { get; set; } = [];

    /// <summary>Image URLs. The first one is the main image.</summary>
    [JsonConverter(typeof(KeyedListConverter<string>))]
    public List<string> Images { get; set; } = [];

    [JsonConverter(typeof(KeyedListConverter<ProductVariationResponse>))]
    public List<ProductVariationResponse> Variations { get; set; } = [];

    public string? Ean { get; set; }

    [JsonConverter(typeof(KeyedListConverter<string>))]
    public List<string> Videos { get; set; } = [];

    [JsonConverter(typeof(KeyedListConverter<string>))]
    public List<string> Files { get; set; } = [];

    public DateTime? Updated { get; set; }
    public DateTime? Created { get; set; }

    [JsonPropertyName("delivery_time")]
    public string? DeliveryTime { get; set; }

    [JsonPropertyName("delivery_time_type")]
    public string? DeliveryTimeType { get; set; }

    [JsonConverter(typeof(KeyedListConverter<BundleItemResponse>))]
    public List<BundleItemResponse> BundleItems { get; set; } = [];
}

public class ProductCategoryResponse
{
    public string? Id { get; set; }
    public string? Name { get; set; }
}

public class ProductAttributeResponse
{
    public string? Id { get; set; }

    /// <summary>dropdown, textinput, textarea or multipleselect.</summary>
    public string? Type { get; set; }

    public string? Name { get; set; }

    /// <summary>A single value, or several for multipleselect attributes.</summary>
    [JsonPropertyName("value")]
    [JsonConverter(typeof(StringOrListConverter))]
    public List<string> Values { get; set; } = [];
}

public class ProductVariationResponse
{
    public string? Id { get; set; }
    public string? Sku { get; set; }

    [JsonPropertyName("base_price")]
    public decimal? BasePrice { get; set; }

    public decimal? Price { get; set; }
    public decimal? Stock { get; set; }
    public string? StockStatus { get; set; }

    [JsonInclude, JsonPropertyName("stock_status")]
    private string? SnakeCaseStockStatus { set => StockStatus ??= value; }

    public bool? StockManagement { get; set; }

    /// <summary>Keyed by attribute id.</summary>
    [JsonConverter(typeof(KeyedDictionaryConverter<VariationAttributeResponse>))]
    public Dictionary<string, VariationAttributeResponse> VersionAttributes { get; set; } = [];
}

public class VariationAttributeResponse
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Value { get; set; }
}

public class BundleItemResponse
{
    public string? Sku { get; set; }
    public int? Quantity { get; set; }
}

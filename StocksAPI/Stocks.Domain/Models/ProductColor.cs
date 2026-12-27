namespace Stocks.Domain.Models;

public class ProductColor
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }

    public string Code { get; set; }

    /// <summary>
    /// SKU of this product and color in the Gomag shop. Null only for colors created before this column existed.
    /// </summary>
    public string? Sku { get; set; }

    public int StockCount { get; set; }

    /// <summary>Whether the nightly sync sends this color's stock to the Gomag shop.</summary>
    public bool IsSyncable { get; set; } = true;
}
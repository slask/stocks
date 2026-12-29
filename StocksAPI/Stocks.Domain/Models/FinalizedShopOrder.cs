namespace Stocks.Domain.Models;

/// <summary>A Gomag order whose products were already taken out of the stock by an order finalized here.</summary>
public class FinalizedShopOrder
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>When the order was placed in the shop, in UTC.</summary>
    public DateTime OrderDate { get; set; }
}

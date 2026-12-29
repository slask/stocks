namespace StocksAPI.Backoffice.SaveOrder;

public class SaveOrderRequest
{
    public string ClientName { get; set; } = string.Empty;
    public List<OrderItemDto> Items { get; set; } = new();

    /// <summary>The Gomag orders this order was generated from. Empty for an order made by hand.</summary>
    public List<ShopOrderDto> ShopOrders { get; set; } = new();
}

public class ShopOrderDto
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
}

public class OrderItemDto
{
    public Guid ProductId { get; set; }
    public Guid ColorId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ColorCode { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

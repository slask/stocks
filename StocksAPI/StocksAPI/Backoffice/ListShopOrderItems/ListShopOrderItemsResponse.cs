using StocksAPI.Backoffice.SaveOrder;

namespace StocksAPI.Backoffice.ListShopOrderItems;

public class ListShopOrderItemsResponse
{
    /// <summary>How many new orders the shop has, including those with no product of ours.</summary>
    public int ShopOrderCount { get; set; }

    /// <summary>The ordered products that exist in our database, in the format <see cref="SaveOrderRequest"/> takes.</summary>
    public List<OrderItemDto> Items { get; set; } = new();
}

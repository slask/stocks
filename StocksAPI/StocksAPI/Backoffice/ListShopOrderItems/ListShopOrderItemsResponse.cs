using StocksAPI.Backoffice.SaveOrder;

namespace StocksAPI.Backoffice.ListShopOrderItems;

public class ListShopOrderItemsResponse
{
    /// <summary>How many new orders the shop has that were not finalized here yet, including those with no product of ours.</summary>
    public int ShopOrderCount { get; set; }

    /// <summary>The shop orders the items come from, to send back when the order is finalized.</summary>
    public List<ShopOrderDto> ShopOrders { get; set; } = new();

    /// <summary>Orders left out because they were already finalized here, although the shop still has them as new.</summary>
    public List<string> AlreadyFinalizedOrderNumbers { get; set; } = new();

    /// <summary>The ordered products that exist in our database, in the format <see cref="SaveOrderRequest"/> takes.</summary>
    public List<OrderItemDto> Items { get; set; } = new();
}

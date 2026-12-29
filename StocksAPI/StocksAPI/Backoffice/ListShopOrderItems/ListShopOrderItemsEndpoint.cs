using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;
using Stocks.GomagAPI;
using StocksAPI.Backoffice.SaveOrder;

namespace StocksAPI.Backoffice.ListShopOrderItems;

/// <summary>
/// The products of the new Gomag orders not finalized here yet, added up, to prefill an order with. Saves nothing: the user reviews the order first.
/// </summary>
public class ListShopOrderItemsEndpoint(
    StocksDbContext db,
    GomagApiClient gomagApiClient,
    ILogger<ListShopOrderItemsEndpoint> logger) : EndpointWithoutRequest<ListShopOrderItemsResponse>
{
    public override void Configure()
    {
        Get("/orders/shop-items");
        Policies("Employee");
    }

    public async override Task HandleAsync(CancellationToken ct)
    {
        // Taken before asking the shop, so that no order it returns is too old to be found among the finalized ones
        var since = DateTime.UtcNow - NewOrders.MaxAge;

        var shopOrders = await gomagApiClient.ListNewOrdersAsync(ct);
        if (!shopOrders.IsSuccess)
        {
            logger.LogError(shopOrders.Exception, "Could not list Gomag orders. Status {StatusCode}: {ErrorMessage}",
                shopOrders.StatusCode, shopOrders.ErrorMessage);
            ThrowError("Could not read the orders from the shop.", StatusCodes.Status502BadGateway);
            return;
        }

        var finalizedNumbers = await db.GetFinalizedShopOrderNumbersAsync(since, ct);

        var alreadyFinalized = shopOrders.Value.Orders.Where(order => finalizedNumbers.Contains(order.GetNumber())).ToList();
        var pendingOrders = shopOrders.Value.Orders.Except(alreadyFinalized).ToList();
        var orderedQuantities = pendingOrders.SumQuantitiesBySku();

        var colors = await db.Products
            .SelectMany(product => product.Colors, (product, color) => new { Product = product, Color = color })
            .Where(row => row.Color.Sku != null)
            .Select(row => new
            {
                row.Color.Sku,
                row.Color.StockCount,
                Item = new OrderItemDto
                {
                    ProductId = row.Product.Id,
                    ColorId = row.Color.Id,
                    ProductName = row.Product.Name,
                    Category = row.Product.Category.ToString(),
                    ColorCode = row.Color.Code
                }
            })
            .ToListAsync(ct);

        var items = new List<OrderItemDto>();
        var matchedSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Matched like in the nightly sync: SKUs that differ only by case or surrounding spaces are the same product
        foreach (var group in colors.GroupBy(color => color.Sku!.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            var quantity = (int)Math.Ceiling(orderedQuantities.GetValueOrDefault(group.Key));
            if (quantity <= 0)
                continue;

            var item = group.OrderByDescending(color => color.StockCount).First().Item;
            item.Quantity = quantity;
            items.Add(item);
            matchedSkus.Add(group.Key);
        }

        // Orders with none of our products are left out: nothing of theirs gets finalized
        var includedOrders = pendingOrders
            .Where(order => order.Items.Any(item => item.Sku is not null && matchedSkus.Contains(item.Sku.Trim())))
            .Select(order => new ShopOrderDto
            {
                OrderNumber = order.GetNumber(),
                OrderDate = order.GetDateUtc() ?? DateTime.UtcNow
            })
            .ToList();

        logger.LogInformation(
            "Found {OrderCount} new shop orders with {SkuCount} different SKUs, {ItemCount} of them in the database. Skipped {FinalizedCount} already finalized",
            pendingOrders.Count, orderedQuantities.Count, items.Count, alreadyFinalized.Count);

        await Send.OkAsync(new ListShopOrderItemsResponse
        {
            ShopOrderCount = pendingOrders.Count,
            ShopOrders = includedOrders,
            AlreadyFinalizedOrderNumbers = alreadyFinalized.Select(order => order.GetNumber()).ToList(),
            Items = items.OrderBy(item => item.ProductName).ThenBy(item => item.ColorCode).ToList()
        }, ct);
    }
}

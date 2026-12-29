using System.Security.Claims;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Stocks.Data;
using Stocks.Domain.Models;
using Stocks.GomagAPI;
using StocksAPI.Data;
using Order = Stocks.Domain.Models.Order;

namespace StocksAPI.Backoffice.SaveOrder;

public class SaveOrderEndpoint(StocksDbContext db, ILogger<SaveOrderEndpoint> logger) : Endpoint<SaveOrderRequest, SaveOrderResponse>
{
    public override void Configure()
    {
        Post("/orders");
        Policies("Employee");
    }

    public async override Task HandleAsync(SaveOrderRequest req, CancellationToken ct)
    {
        // Extract username from the JWT token
        var username = User.Identity?.Name ?? "unknown";

        await RememberShopOrdersAsync(req.ShopOrders, ct);

        // Create the order entity
        var order = new Order
        {
            Id = Guid.NewGuid(),
            ClientName = req.ClientName,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = username,
            Items = new List<OrderItem>()
        };

        // Convert request items to order items and validate they exist in stock
        var stockUpdates = new List<(Guid ProductId, Guid ColorId, int Quantity)>();

        foreach (var itemDto in req.Items)
        {
            // Parse the category from string to enum
            if (!Enum.TryParse<ProductType>(itemDto.Category, out var category))
            {
                ThrowError($"Invalid category: {itemDto.Category}");
                return;
            }
            
            if (itemDto.ProductId == Guid.Empty)
            {
                ThrowError($"Invalid product ID format: {itemDto.ProductId}");
                return;
            }

            if (itemDto.ColorId == Guid.Empty)
            {
                ThrowError($"Invalid color ID format: {itemDto.ColorId}");
                return;
            }

            var orderItem = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = itemDto.ProductId,
                ColorId = itemDto.ColorId,
                ProductName = itemDto.ProductName,
                Category = category,
                ColorCode = itemDto.ColorCode,
                Quantity = itemDto.Quantity
            };

            order.Items.Add(orderItem);
            stockUpdates.Add((itemDto.ProductId, itemDto.ColorId, itemDto.Quantity));
        }

        // Update stock quantities
        foreach (var (productId, colorId, quantity) in stockUpdates)
        {
            var product = await db.Products
                .Include(p => p.Colors)
                .FirstOrDefaultAsync(p => p.Id == productId, ct);

            if (product == null)
            {
                ThrowError($"Product with ID {productId} not found in stock.");
                return;
            }

            var color = product.Colors.FirstOrDefault(c => c.Id == colorId);
            if (color == null)
            {
                ThrowError($"Color with ID {colorId} not found for product {product.Name}.");
                return;
            }

            // Check if there's sufficient stock
            if (color.StockCount < quantity)
            {
                logger.LogWarning("Insufficient stock for {ProductName} (Color: {ColorCode}). Available: {ColorStockCount}, Requested: {Quantity}", product.Name, color.Code, color.StockCount, quantity);
                color.StockCount = 0;
            }
            else
            {
                // Subtract the ordered quantity from stock
                color.StockCount -= quantity;
            }
        }

        // Save to database
        await db.Orders.AddAsync(order, ct);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (req.ShopOrders.Count > 0
            && exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Someone else finalized the same shop orders after we checked. Nothing was saved
            ThrowAlreadyFinalized(req.ShopOrders.Select(shopOrder => shopOrder.OrderNumber));
        }

        // Return response
        await Send.OkAsync(new SaveOrderResponse
        {
            OrderId = order.Id,
            Message = "Order saved successfully and stock updated"
        }, ct);
    }

    /// <summary>
    /// Adds the shop orders to the finalized ones, to be saved together with the order.
    /// Refuses the order when another one already took their products out of the stock.
    /// </summary>
    private async Task RememberShopOrdersAsync(List<ShopOrderDto> shopOrders, CancellationToken ct)
    {
        if (shopOrders.Count == 0)
            return;

        // Goes further back than usual only for an order generated earlier and left unfinished
        var since = shopOrders.Min(shopOrder => shopOrder.OrderDate.ToUniversalTime());
        if (since > DateTime.UtcNow - NewOrders.MaxAge)
            since = DateTime.UtcNow - NewOrders.MaxAge;

        var numbers = shopOrders.Select(shopOrder => shopOrder.OrderNumber).ToList();
        var alreadyFinalized = await db.FinalizedShopOrders
            .Where(finalized => finalized.OrderDate >= since && numbers.Contains(finalized.OrderNumber))
            .Select(finalized => finalized.OrderNumber)
            .ToListAsync(ct);

        if (alreadyFinalized.Count > 0)
            ThrowAlreadyFinalized(alreadyFinalized);

        db.FinalizedShopOrders.AddRange(shopOrders.Select(shopOrder => new FinalizedShopOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = shopOrder.OrderNumber,
            OrderDate = shopOrder.OrderDate.ToUniversalTime()
        }));
    }

    private void ThrowAlreadyFinalized(IEnumerable<string> orderNumbers) =>
        ThrowError($"These shop orders were already finalized: {string.Join(", ", orderNumbers)}. " +
                   "Clear this order and generate it again.", StatusCodes.Status409Conflict);
}

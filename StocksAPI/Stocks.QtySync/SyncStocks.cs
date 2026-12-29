using System.Diagnostics;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stocks.Data;
using Stocks.Domain.Models;
using Stocks.GomagAPI;
using Stocks.GomagAPI.Requests;
using Stocks.GomagAPI.Responses;

namespace Stocks.QtySync;

/// <summary>Sends the stock from our database to the Gomag shop every night. Nothing is copied the other way.</summary>
public class SyncStocks(
    ILogger<SyncStocks> logger,
    StocksDbContext db,
    GomagApiClient apiClient,
    IConfiguration configuration)
{
    [Function("SyncStocks")]
    //public async Task Run([TimerTrigger("0 */1 * * * *")] TimerInfo myTimer, CancellationToken cancellationToken)
    public async Task Run([TimerTrigger("0 30 23 * * *")] TimerInfo myTimer, CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        logger.LogInformation("Stock sync started");

        try
        {
            await SaveRunAsync(await SyncAsync(cancellationToken), startedAt);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Stock sync stopped before it finished");
            await SaveRunAsync(SyncReport.Stopped(exception.Message), startedAt);
            throw;
        }

        if (myTimer.ScheduleStatus is not null)
            logger.LogInformation("Next timer schedule at: {nextSchedule}", myTimer.ScheduleStatus.Next);
    }

    /// <summary>Runs the whole update and returns the report to show in the admin page.</summary>
    private async Task<string> SyncAsync(CancellationToken cancellationToken)
    {
        // Taken before asking the shop, so that no order it returns is too old to be found among the finalized ones
        var since = DateTime.UtcNow - NewOrders.MaxAge;

        // Without the orders we would put already sold items back on sale, so nothing is sent when they are missing
        var orders = await apiClient.ListNewOrdersAsync(cancellationToken);
        if (!orders.IsSuccess)
        {
            logger.LogError(orders.Exception, "Could not list Gomag orders. Status {statusCode}: {errorMessage}",
                orders.StatusCode, orders.ErrorMessage);
            return SyncReport.OrdersNotRead(orders.ErrorMessage);
        }

        // The products of these orders were already taken out of our stock, even if the shop still has them as new
        var finalizedNumbers = await db.GetFinalizedShopOrderNumbersAsync(since, cancellationToken);
        var skippedOrders = orders.Value.Orders.RemoveAll(order => finalizedNumbers.Contains(order.GetNumber()));
        if (skippedOrders > 0)
            logger.LogInformation("Skipped {orderCount} new orders already finalized here", skippedOrders);

        var orderedQuantities = orders.Value.Orders.SumQuantitiesBySku();
        var products = await BuildStockUpdatesAsync(orderedQuantities, cancellationToken);
        logger.LogInformation("Prepared {productCount} products. New orders: {orderCount}, with {skuCount} different SKUs",
            products.Count, orders.Value.Orders.Count, orderedQuantities.Count);

        if (products.Count == 0)
            return SyncReport.NoProducts();

        // Keep this the last step before sending, so a whitelisted run does everything a full run does
        int? skipped = null;
        if (IsWhitelistEnabled())
        {
            var total = products.Count;
            products = products.Where(product => SkuWhitelist.Contains(product.Sku)).ToList();
            skipped = total - products.Count;
            logger.LogInformation("The SKU whitelist is on: {skippedCount} products skipped, sending {products}",
                skipped, string.Join(", ", products.Select(product => $"{product.Sku}={product.Stock}")));

            if (products.Count == 0)
                return SyncReport.NothingWhitelisted(total);
        }

        // The client retries what fails and logs what is left
        var update = await apiClient.UpdatePriceAndStockAsync(
            new UpdatePriceAndStockRequest { Products = products }, cancellationToken);

        var failures = update.IsSuccess
            ? update.Value.Items.Where(item => !item.IsSuccess).Select(item => (item.Sku!, Explain(item))).ToList()
            : products.Select(product => (product.Sku!, update.ErrorMessage)).ToList();

        return SyncReport.Finished(products.Count, skipped, failures);
    }

    /// <summary>One update per product and color, with the stock left after the new orders.</summary>
    private async Task<List<ProductInventoryRequest>> BuildStockUpdatesAsync(
        Dictionary<string, decimal> orderedQuantities,
        CancellationToken cancellationToken)
    {
        // Only colors marked for sync are sent. Those without a SKU cannot be matched to a shop product
        var colors = (await db.Products
                .SelectMany(product => product.Colors, (product, color) => new { color.Sku, color.StockCount, color.IsSyncable })
                .Where(color => color.IsSyncable)
                .ToListAsync(cancellationToken))
            .Where(color => !string.IsNullOrWhiteSpace(color.Sku))
            .ToList();

        var updates = new List<ProductInventoryRequest>();

        // SKUs that differ only by case or surrounding spaces are the same product in the shop
        foreach (var group in colors.GroupBy(color => color.Sku!.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            if (group.Count() > 1)
                logger.LogWarning("{count} colors in the database share the SKU {sku}. Their stock is added up", group.Count(), group.Key);

            var left = group.Sum(color => color.StockCount) - orderedQuantities.GetValueOrDefault(group.Key);

            updates.Add(new ProductInventoryRequest
            {
                Sku = group.Key,
                // More can be ordered than we have, but the shop cannot show less than 0
                Stock = (int)Math.Max(0, Math.Floor(left))
            });
        }

        return updates;
    }

    // Only an explicit "false" turns it off, so a missing or mistyped setting cannot update the whole shop
    private bool IsWhitelistEnabled() =>
        !string.Equals(configuration[SkuWhitelist.EnabledSetting]?.Trim(), "false", StringComparison.OrdinalIgnoreCase);

    private static string Explain(InventoryItemResponse item) => item.Status == "404"
        ? "No product with this SKU in the Gomag shop"
        : item.ErrorMessage ?? $"Gomag answered with code {item.Status}";

    /// <summary>
    /// Saves the report for the admin page. Never throws: by now the shop may already be updated, and the report is also logged.
    /// </summary>
    private async Task SaveRunAsync(string report, long startedAt)
    {
        var status = SyncReport.WithDuration(report, Stopwatch.GetElapsedTime(startedAt));
        logger.LogInformation("Stock sync result: {status}", status);

        try
        {
            db.StockSyncRuns.Add(new StockSyncRun { CreatedAt = DateTime.UtcNow, Status = status });
            // Not cancelled with the function, so that an interrupted run still leaves a report
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not save the result of the stock sync");
        }
    }
}

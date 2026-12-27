using System.Diagnostics;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stocks.Data;
using Stocks.Domain.Models;
using Stocks.QtySync.Gomag;
using Stocks.QtySync.Gomag.Requests;
using Stocks.QtySync.Gomag.Responses;

namespace Stocks.QtySync;

/// <summary>Sends the stock from our database to the Gomag shop every night. Nothing is copied the other way.</summary>
public class SyncStocks(
    ILogger<SyncStocks> logger,
    StocksDbContext db,
    GomagApiClient apiClient,
    IConfiguration configuration)
{
    private const string NewOrderStatusId = "1";

    // Gomag sends order dates without an offset. The shop is Romanian, so they are read as Romanian time.
    private static readonly TimeZoneInfo ShopTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");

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
        // Without the orders we would put already sold items back on sale, so nothing is sent when they are missing
        var orders = await ListNewOrdersAsync(cancellationToken);
        if (!orders.IsSuccess)
        {
            logger.LogError(orders.Exception, "Could not list Gomag orders. Status {statusCode}: {errorMessage}",
                orders.StatusCode, orders.ErrorMessage);
            return SyncReport.OrdersNotRead(orders.ErrorMessage);
        }

        var orderedQuantities = SumQuantitiesBySku(orders.Value.Orders);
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

    /// <summary>The orders of the last 24 hours that nobody has processed yet.</summary>
    private async Task<Result<ListOrdersResponse>> ListNewOrdersAsync(CancellationToken cancellationToken)
    {
        var since = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow.AddHours(-24), ShopTimeZone).DateTime;

        var result = await apiClient.ListOrdersAsync(new ListOrdersRequest
        {
            StatusIds = NewOrderStatusId,
            // Gomag only filters by whole days and does not say if the start day is included, so ask for one more
            StartDate = DateOnly.FromDateTime(since).AddDays(-1)
        }, allPages: true, cancellationToken);

        // An order without a date is kept: showing too little stock is safer than selling what we do not have
        if (result.IsSuccess)
            result.Value.Orders.RemoveAll(order => order.Date < since);

        return result;
    }

    private static Dictionary<string, decimal> SumQuantitiesBySku(IEnumerable<OrderResponse> orders) =>
        orders
            .SelectMany(order => order.Items)
            .Where(item => !string.IsNullOrWhiteSpace(item.Sku))
            .GroupBy(item => item.Sku!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity ?? 0), StringComparer.OrdinalIgnoreCase);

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

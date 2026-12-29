using Stocks.GomagAPI.Requests;
using Stocks.GomagAPI.Responses;

namespace Stocks.GomagAPI;

/// <summary>The shop orders that nobody has processed yet. Shared, so the nightly sync and the API see the same ones.</summary>
public static class NewOrders
{
    private const string NewOrderStatusId = "1";

    /// <summary>Older orders are ignored, even if they are still marked as new.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    // Gomag sends order dates without an offset. The shop is Romanian, so they are read as Romanian time.
    private static readonly TimeZoneInfo ShopTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");

    /// <summary>The orders of the last 7 days that nobody has processed yet.</summary>
    public static async Task<Result<ListOrdersResponse>> ListNewOrdersAsync(
        this GomagApiClient apiClient, CancellationToken cancellationToken = default)
    {
        var since = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow - MaxAge, ShopTimeZone).DateTime;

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

    /// <summary>The number that identifies the order among those finalized here.</summary>
    public static string GetNumber(this OrderResponse order) => order.Number ?? order.Id ?? string.Empty;

    /// <summary>When the order was placed, in UTC. Null when Gomag sent no date.</summary>
    public static DateTime? GetDateUtc(this OrderResponse order) =>
        order.Date is { } date ? new DateTimeOffset(date, ShopTimeZone.GetUtcOffset(date)).UtcDateTime : null;

    /// <summary>
    /// The total quantity ordered of each SKU. SKUs that differ only by case or surrounding spaces are the same product.
    /// </summary>
    public static Dictionary<string, decimal> SumQuantitiesBySku(this IEnumerable<OrderResponse> orders) =>
        orders
            .SelectMany(order => order.Items)
            .Where(item => !string.IsNullOrWhiteSpace(item.Sku))
            .GroupBy(item => item.Sku!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Quantity ?? 0), StringComparer.OrdinalIgnoreCase);
}

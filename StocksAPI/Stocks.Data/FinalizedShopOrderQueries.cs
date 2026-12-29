using Microsoft.EntityFrameworkCore;

namespace Stocks.Data;

public static class FinalizedShopOrderQueries
{
    /// <summary>
    /// The numbers of the shop orders already finalized here, among those placed since the given UTC time.
    /// The table keeps growing, so the date is not optional.
    /// </summary>
    public static async Task<HashSet<string>> GetFinalizedShopOrderNumbersAsync(
        this StocksDbContext db, DateTime since, CancellationToken cancellationToken) =>
        (await db.FinalizedShopOrders
            .Where(finalized => finalized.OrderDate >= since)
            .Select(finalized => finalized.OrderNumber)
            .ToListAsync(cancellationToken))
        .ToHashSet();
}

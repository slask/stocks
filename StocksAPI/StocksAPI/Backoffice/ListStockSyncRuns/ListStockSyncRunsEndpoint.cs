using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;

namespace StocksAPI.Backoffice.ListStockSyncRuns;

public class ListStockSyncRunsEndpoint(StocksDbContext db) : Endpoint<ListStockSyncRunsRequest, ListStockSyncRunsResponse>
{
    public override void Configure()
    {
        Get("/stock-sync-runs");
        Policies("Admin");
    }

    public async override Task HandleAsync(ListStockSyncRunsRequest req, CancellationToken ct)
    {
        var pageNumber = Math.Max(1, req.PageNumber);
        var pageSize = Math.Clamp(req.PageSize, 1, 100);

        var totalCount = await db.StockSyncRuns.CountAsync(ct);

        var runs = await db.StockSyncRuns
            .OrderByDescending(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new StockSyncRunRow
            {
                Id = r.Id,
                Date = r.CreatedAt,
                Status = r.Status
            })
            .ToListAsync(ct);

        await Send.ResponseAsync(new ListStockSyncRunsResponse
        {
            Items = runs,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        }, cancellation: ct);
    }
}

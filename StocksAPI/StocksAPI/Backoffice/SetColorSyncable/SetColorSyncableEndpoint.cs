using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;
using Stocks.Domain.Models;

namespace StocksAPI.Backoffice.SetColorSyncable;

public class SetColorSyncableEndpoint(StocksDbContext db) : Endpoint<SetColorSyncableRequest>
{
    public override void Configure()
    {
        Put("/product/{ProductId}/colors/{ColorId}/syncable");
        Policies("Admin");
    }

    public async override Task HandleAsync(SetColorSyncableRequest req, CancellationToken ct)
    {
        var color = await db.Set<ProductColor>()
            .FirstOrDefaultAsync(c => c.Id == req.ColorId && c.ProductId == req.ProductId, ct);

        if (color == null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        color.IsSyncable = req.IsSyncable!.Value;
        await db.SaveChangesAsync(ct);

        await Send.NoContentAsync(ct);
    }
}

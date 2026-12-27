using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;
using StocksAPI.Data;

namespace StocksAPI.Backoffice.ListProducts;

public class ListProductsEndpoint(StocksDbContext db) : EndpointWithoutRequest<ListProductsResponse>
{
    public override void Configure()
    {
        Get("products");
        Policies("Employee");
    }

    public async override Task HandleAsync(CancellationToken ct)
    {
        var products = await db.Products
            .Include(p => p.Colors).ToListAsync(cancellationToken: ct);
        var productItems = products.SelectMany(product => product.Colors.Any()
            ? product.Colors.Select(color => new ProductItem
            {
                ProductId = product.Id,
                ColorId = color.Id,
                ProductName = product.Name,
                Category = product.Category.ToString(),
                Sku = color.Sku,
                ColorCode = color.Code,
                StockCount = color.StockCount,
                IsSyncable = color.IsSyncable
            })
            : new List<ProductItem>
            {
                new()
                {
                    ColorId = null,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Category = product.Category.ToString(),
                    Sku = null,
                    ColorCode = null,
                    StockCount = 0
                }
            }).ToList();

        await Send.ResponseAsync(new ListProductsResponse
        {
            Items = productItems
        }, cancellation: ct);
    }
}
using Microsoft.AspNetCore.Mvc;

namespace StocksAPI.Backoffice.AddColorToProduct;

public class AddColorToProductRequest
{
    [FromRoute] public Guid ProductId { get; set; }

    public string Code { get; set; }
    public string Sku { get; set; }
    public int ExistingQuantity { get; set; }
    public bool IsSyncable { get; set; } = true;
}
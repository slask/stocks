using Microsoft.AspNetCore.Mvc;
using Stocks.Domain.Models;

namespace StocksAPI.Backoffice.EditProduct;

public class EditProductRequest
{
    [FromRoute] public Guid Id { get; set; }
    public string Name { get; set; }
    public ProductType Category { get; set; }
    
    public Guid? ColorId { get; set; }

    /// <summary>SKU of the color. Required when <see cref="ColorId"/> is set.</summary>
    public string? Sku { get; set; }
    
    public int QuantityToAdd { get; set; }

    /// <summary>Left unchanged when not sent.</summary>
    public bool? IsSyncable { get; set; }
}
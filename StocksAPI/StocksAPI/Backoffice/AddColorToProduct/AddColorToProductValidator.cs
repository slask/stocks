using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;
using Stocks.Domain.Models;

namespace StocksAPI.Backoffice.AddColorToProduct;

public class AddColorToProductValidator : Validator<AddColorToProductRequest>
{
    public AddColorToProductValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Product ID is required");

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Color code is required")
            .MaximumLength(20).WithMessage("Color code cannot exceed 20 characters")
            .Matches("^[A-Za-z0-9]+$").WithMessage("Color code can only contain letters and numbers");

        RuleFor(x => x.Sku)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("SKU is required")
            .MaximumLength(150).WithMessage("SKU cannot exceed 150 characters")
            .MustAsync(async (sku, ct) =>
            {
                var db = Resolve<StocksDbContext>();
                return !await db.Set<ProductColor>()
                    .AnyAsync(c => c.Sku != null && c.Sku.ToLower() == sku.Trim().ToLower(), ct);
            })
            .WithMessage(x => $"SKU '{x.Sku.Trim()}' is already used by another color");

        RuleFor(x => x.ExistingQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative");
    }
}
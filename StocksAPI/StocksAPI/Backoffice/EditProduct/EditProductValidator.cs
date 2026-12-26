using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Stocks.Data;
using Stocks.Domain.Models;
using StocksAPI.Data;

namespace StocksAPI.Backoffice.EditProduct;

public class EditProductValidator : Validator<EditProductRequest>
{
    public EditProductValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty()
            .WithMessage("Product ID is required");

        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Product name is required")
            .MaximumLength(100)
            .WithMessage("Product name cannot exceed 100 characters")
            .MustAsync(async (request, name, ct) =>
            {
                var db = Resolve<StocksDbContext>();
                return !await db.Products
                    .AnyAsync(p => p.Name.ToLower() == name.ToLower() && p.Id != request.Id, ct);
            })
            .WithMessage("A product with this name already exists");

        RuleFor(x => x.Category)
            .IsInEnum()
            .WithMessage("Invalid product category");

        RuleFor(x => x.Sku)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("SKU is required")
            .MaximumLength(150)
            .WithMessage("SKU cannot exceed 150 characters")
            .MustAsync(async (request, sku, ct) =>
            {
                var db = Resolve<StocksDbContext>();
                return !await db.Set<ProductColor>()
                    .AnyAsync(c => c.Sku != null && c.Sku.ToLower() == sku!.Trim().ToLower() && c.Id != request.ColorId, ct);
            })
            .WithMessage(x => $"SKU '{x.Sku!.Trim()}' is already used by another color")
            .When(x => x.ColorId.HasValue);
    }
}
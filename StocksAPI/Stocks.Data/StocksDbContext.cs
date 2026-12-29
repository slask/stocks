using Microsoft.EntityFrameworkCore;
using Stocks.Domain.Models;

namespace Stocks.Data;

public class StocksDbContext(DbContextOptions<StocksDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<StockSyncRun> StockSyncRuns { get; set; }
    public DbSet<FinalizedShopOrder> FinalizedShopOrders { get; set; }
    
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        // Set global convention for converting enums to strings
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(50);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Product entity
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Category).IsRequired();

            // Configure relationship with ProductColor
            entity.HasMany(e => e.Colors)
                  .WithOne()
                  .HasForeignKey(e => e.ProductId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure ProductColor entity
        modelBuilder.Entity<ProductColor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Sku).HasMaxLength(150);
            // Unique across all products. Any number of colors can still have no SKU
            entity.HasIndex(e => e.Sku).IsUnique().HasFilter("\"Sku\" IS NOT NULL");
            entity.Property(e => e.StockCount).IsRequired().HasDefaultValue(0);
            // The sentinel makes EF save an unchecked box as false instead of applying the database default
            entity.Property(e => e.IsSyncable).IsRequired().HasDefaultValue(true).HasSentinel(true);
        });
        
        // Configure Order entity
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.ClientName).IsRequired().HasMaxLength(100);
            entity.Property(o => o.CreatedAt).IsRequired();
            entity.Property(o => o.CreatedBy).HasMaxLength(100);
        });

        // Configure OrderItem entity
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(oi => oi.Id);
            entity.Property(oi => oi.ProductId).IsRequired();
            entity.Property(oi => oi.ColorId).IsRequired();
            entity.Property(oi => oi.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(oi => oi.ColorCode).IsRequired();
            entity.Property(oi => oi.Quantity).IsRequired();
            
            // Configure relationship
            entity.HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure StockSyncRun entity
        modelBuilder.Entity<StockSyncRun>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.CreatedAt).IsRequired();
            entity.Property(r => r.Status).IsRequired();
        });

        // Configure FinalizedShopOrder entity
        modelBuilder.Entity<FinalizedShopOrder>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.OrderNumber).IsRequired().HasMaxLength(50);
            entity.Property(o => o.OrderDate).IsRequired();
            // The date comes first because every search filters by it. Unique so that two users finalizing
            // the same shop order at the same moment cannot take its products out of the stock twice
            entity.HasIndex(o => new { o.OrderDate, o.OrderNumber }).IsUnique();
        });
    }
}

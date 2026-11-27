using Microsoft.EntityFrameworkCore;
using Minto.Api.Domain;

namespace Minto.Api.Data;
public sealed class MintoDbContext(DbContextOptions<MintoDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartLine> CartLines => Set<CartLine>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>().HasKey(x => x.Id); b.Entity<Product>().Property(x => x.Price).HasPrecision(12, 2);
        b.Entity<InventoryItem>().HasKey(x => x.ProductId); b.Entity<InventoryItem>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<Order>().HasKey(x => x.Id); b.Entity<Order>().HasIndex(x => x.IdempotencyKey).IsUnique(); b.Entity<Order>().Property(x => x.Total).HasPrecision(12, 2); b.Entity<Order>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OrderId);
        b.Entity<OrderLine>().HasKey(x => x.Id); b.Entity<OrderLine>().Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Entity<Cart>().HasKey(x => x.Id); b.Entity<Cart>().HasIndex(x => x.CustomerId).IsUnique(); b.Entity<Cart>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CartId);
        b.Entity<CartLine>().HasKey(x => x.Id); b.Entity<CartLine>().HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        b.Entity<OutboxMessage>().HasKey(x => x.Id);
    }
}
public static class Seed
{
    public static async Task SeedAsync(MintoDbContext db)
    {
        if (await db.Products.AnyAsync()) return;
        var items = new[] { ("Tomato", "Fresh produce", 20m, 40), ("Onion", "Fresh produce", 28m, 40), ("Aavin Milk", "Dairy", 28m, 25), ("Potato", "Fresh produce", 24m, 35), ("Carrot", "Fresh produce", 32m, 30), ("Banana", "Fruits", 40m, 35), ("Bread", "Bakery", 30m, 20) };
        foreach (var x in items) { var p = new Product { Name = x.Item1, Category = x.Item2, Price = x.Item3, IsActive = true }; db.Products.Add(p); await db.SaveChangesAsync(); db.Inventory.Add(new InventoryItem { ProductId = p.Id, Available = x.Item4, Reserved = 0 }); }
        await db.SaveChangesAsync();
    }
}

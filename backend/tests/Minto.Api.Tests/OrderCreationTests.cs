using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Minto.Api.Commerce.Orders;
using Minto.Infrastructure.Persistence;
using Minto.Domain;
using Minto.Application.Features.Orders.Commands;
using Minto.Application.Features.Orders.Handlers;
using Xunit;

namespace Minto.Api.Tests;

public sealed class OrderCreationTests
{
    [Fact]
    public async Task Creating_order_reserves_stock_and_clears_customer_cart()
    {
        await using var db = NewDb();
        var product = new Product { Name = "Tomato", Category = "Fresh produce", Price = 20m, IsActive = true };
        db.Products.Add(product);
        db.Inventory.Add(new InventoryItem { ProductId = product.Id, Available = 5 });
        var cart = new Cart { CustomerId = "customer-1" };
        cart.Lines.Add(new CartLine { CartId = cart.Id, ProductId = product.Id, Quantity = 2 });
        db.Carts.Add(cart);
        await db.SaveChangesAsync();

        var order = await new CreateOrderHandler(db).Handle(new CreateOrderCommand(
            "12 Minto Street", "COD", [new CreateOrderItem(product.Id, 2)], null, "customer-1", "checkout-1"), CancellationToken.None);

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(2, order.Lines.Single().Quantity);
        Assert.Equal(3, await db.Inventory.Where(x => x.ProductId == product.Id).Select(x => x.Available).SingleAsync());
        Assert.Empty(await db.CartLines.Where(x => x.CartId == cart.Id).ToListAsync());
    }

    [Fact]
    public async Task Same_idempotency_key_returns_existing_order_without_reserving_twice()
    {
        await using var db = NewDb();
        var product = new Product { Name = "Bread", Category = "Bakery", Price = 30m, IsActive = true };
        db.Products.Add(product);
        db.Inventory.Add(new InventoryItem { ProductId = product.Id, Available = 4 });
        await db.SaveChangesAsync();
        var command = new CreateOrderCommand("12 Minto Street", "COD", [new CreateOrderItem(product.Id, 1)], null, "customer-1", "same-key");

        var first = await new CreateOrderHandler(db).Handle(command, CancellationToken.None);
        var second = await new CreateOrderHandler(db).Handle(command, CancellationToken.None);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(3, await db.Inventory.Where(x => x.ProductId == product.Id).Select(x => x.Available).SingleAsync());
    }

    [Fact]
    public async Task Idempotency_keys_are_scoped_to_the_customer()
    {
        await using var db = NewDb();
        var product = new Product { Name = "Bread", Category = "Bakery", Price = 30m, IsActive = true };
        db.Products.Add(product);
        db.Inventory.Add(new InventoryItem { ProductId = product.Id, Available = 4 });
        await db.SaveChangesAsync();
        var first = await new CreateOrderHandler(db).Handle(new("12 Minto Street", "COD", [new CreateOrderItem(product.Id, 1)], null, "customer-1", "shared-key"), CancellationToken.None);
        var second = await new CreateOrderHandler(db).Handle(new("12 Minto Street", "COD", [new CreateOrderItem(product.Id, 1)], null, "customer-2", "shared-key"), CancellationToken.None);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal("customer-2", second.CustomerId);
        Assert.Equal(2, (await db.Inventory.SingleAsync()).Available);
    }

    [Fact]
    public async Task Invalid_later_line_leaves_inventory_and_cart_unchanged()
    {
        await using var db = NewDb();
        var product = new Product { Name = "Bread", Category = "Bakery", Price = 30m, IsActive = true };
        db.Products.Add(product);
        db.Inventory.Add(new InventoryItem { ProductId = product.Id, Available = 4 });
        await db.SaveChangesAsync();
        var command = new CreateOrderCommand("12 Minto Street", "COD", [new CreateOrderItem(product.Id, 1), new CreateOrderItem(Guid.NewGuid(), 1)], null, "customer-1", null);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => new CreateOrderHandler(db).Handle(command, CancellationToken.None));
        await db.SaveChangesAsync();
        Assert.Empty(await db.Orders.ToListAsync());
        Assert.Equal(4, (await db.Inventory.SingleAsync()).Available);
        Assert.Equal(0, (await db.Inventory.SingleAsync()).Reserved);
    }

    private static MintoDbContext NewDb() => new(new DbContextOptionsBuilder<MintoDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}

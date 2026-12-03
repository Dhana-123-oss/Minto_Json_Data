using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Commerce.Products;

/// <summary><c>GET /api/v1/commerce/products</c> — lists active products.</summary>
public static class ListProducts
{
    /// <summary>Maps the product-list route.</summary>
    public static IEndpointRouteBuilder MapListProducts(this IEndpointRouteBuilder group)
    {
        group.MapGet("", HandleAsync).WithName("ListProducts").AllowAnonymous().Produces<ProductResponse[]>();
        return group;
    }

    private static async Task<IResult> HandleAsync(MintoDbContext db, string? search, string? category, CancellationToken ct)
    {
        var products = db.Products.Where(product => product.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            products = products.Where(product => product.Name.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category)) products = products.Where(product => product.Category == category.Trim());
        var result = await products.OrderBy(product => product.Category).ThenBy(product => product.Name)
            .Select(product => new ProductResponse(product.Id, product.Name, product.Category, product.Price, product.Unit,
                db.Inventory.Where(stock => stock.ProductId == product.Id).Select(stock => (int?)stock.Available).FirstOrDefault() ?? 0))
            .ToArrayAsync(ct);
        return Results.Ok(result);
    }
}

/// <summary>A product returned by the catalog contract.</summary>
public sealed record ProductResponse(Guid Id, string Name, string Category, decimal Price, string Unit, int AvailableQuantity)
{
    public bool Available => AvailableQuantity > 0;
}

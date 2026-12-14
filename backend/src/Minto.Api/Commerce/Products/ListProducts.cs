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

    private static async Task<IResult> HandleAsync(MintoDbContext db, string? search, string? category, string? storeId, CancellationToken ct)
    {
        var products = db.Products.Where(product => product.IsActive);
        if (!string.IsNullOrWhiteSpace(storeId))
            products = products.Where(product => !db.StoreProductAvailability.Any(availability => availability.ProductId == product.Id && availability.StoreId == storeId && !availability.Available));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            products = products.Where(product => product.Name.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(category)) products = products.Where(product => product.Category == category.Trim());
        var result = await products.OrderBy(product => product.Category).ThenBy(product => product.Name)
            .Select(product => new ProductResponse(product.Id, product.Name, product.Category, string.IsNullOrWhiteSpace(storeId) ? product.Price : db.StoreProductPrices.Where(price => price.ProductId == product.Id && price.StoreId == storeId).Select(price => (decimal?)price.Price).FirstOrDefault() ?? product.Price, product.Unit,
                string.IsNullOrWhiteSpace(storeId) ? db.Inventory.Where(stock => stock.ProductId == product.Id).Select(stock => (int?)stock.Available).FirstOrDefault() ?? 0 : db.StoreInventory.Where(stock => stock.ProductId == product.Id && stock.StoreId == storeId).Select(stock => (int?)stock.Available).FirstOrDefault() ?? 0))
            .ToArrayAsync(ct);
        var ids = result.Select(product => product.Id).ToArray();
        var images = await db.ProductImages.Where(image => ids.Contains(image.ProductId)).OrderBy(image => image.SortOrder).ThenBy(image => image.CreatedAt).ToListAsync(ct);
        return Results.Ok(result.Select(product => product with { ImageUrls = images.Where(image => image.ProductId == product.Id).Select(image => image.Url).ToArray() }));
    }
}

/// <summary>A product returned by the catalog contract.</summary>
public sealed record ProductResponse(Guid Id, string Name, string Category, decimal Price, string Unit, int AvailableQuantity)
{
    public string[] ImageUrls { get; init; } = [];
    public bool Available => AvailableQuantity > 0;
}

using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Minto.Api.Commerce.Orders;
using Minto.Infrastructure.Persistence;
using Minto.Domain;

namespace Minto.Api.Operations.Rider;

/// <summary><c>GET /api/v1/operations/rider/queue</c> — lists delivery-ready orders.</summary>
public static class ListRiderQueue
{
    /// <summary>Maps the rider queue route.</summary>
    public static IEndpointRouteBuilder MapListRiderQueue(this IEndpointRouteBuilder group)
    {
        group.MapGet("/queue", HandleAsync).WithName("ListRiderQueue").Produces<OrderResponse[]>(); return group;
    }

    private static async Task<IResult> HandleAsync(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var admin = user.IsInRole("Admin");
        var orders = await db.Orders.Include(order => order.Lines)
            .Where(order => (order.Status == OrderStatus.ReadyForPickup || order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.ArrivedAtStore || order.Status == OrderStatus.OutForDelivery || order.Status == OrderStatus.FailedDelivery || order.Status == OrderStatus.ReturningToStore)
                && (admin || order.RiderId == actor))
            .OrderBy(order => order.CreatedAt).ToArrayAsync(ct);
        var storeIds = orders.Select(x => x.StoreId).Where(x => x is not null).Distinct().ToArray();
        var stores = await db.Stores.Where(x => storeIds.Contains(x.Id.ToString())).ToDictionaryAsync(x => x.Id.ToString(), ct);
        return Results.Ok(orders.Select(order =>
        {
            stores.TryGetValue(order.StoreId ?? "", out var store);
            return OrderResponse.From(order) with { PickupCode = null, PickupAddress = store?.Address, PickupLatitude = store?.Latitude, PickupLongitude = store?.Longitude };
        }).ToArray());
    }
}

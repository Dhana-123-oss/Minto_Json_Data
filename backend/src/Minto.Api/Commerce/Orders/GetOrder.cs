using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;
using System.Security.Claims;

namespace Minto.Api.Commerce.Orders;

/// <summary><c>GET /api/v1/commerce/orders/{id}</c> — gets one order.</summary>
public static class GetOrder
{
    /// <summary>Maps the order-detail route.</summary>
    public static IEndpointRouteBuilder MapGetOrder(this IEndpointRouteBuilder group)
    {
        group.MapGet("/{id:guid}", HandleAsync).WithName("GetOrder").Produces<OrderResponse>().ProducesProblem(404);
        return group;
    }

    private static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        await db.Orders.Include(order => order.Lines).SingleOrDefaultAsync(order => order.Id == id && order.CustomerId == user.FindFirstValue(ClaimTypes.NameIdentifier), ct) is { } order
            ? Results.Ok(OrderResponse.From(order) with { DeliveryOtp = order.RequiresOpenBoxDelivery && order.Status != Minto.Domain.OrderStatus.Delivered ? order.DeliveryOtp : null })
            : Results.NotFound();
}

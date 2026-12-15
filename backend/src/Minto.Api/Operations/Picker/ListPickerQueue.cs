using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Minto.Infrastructure.Persistence;
using Minto.Api.Commerce.Orders;
using Minto.Domain;

namespace Minto.Api.Operations.Picker;

/// <summary><c>GET /api/v1/operations/picker/queue</c> — lists orders waiting for picking.</summary>
public static class ListPickerQueue
{
    /// <summary>Maps the picker queue route.</summary>
    public static IEndpointRouteBuilder MapListPickerQueue(this IEndpointRouteBuilder group)
    {
        group.MapGet("/queue", HandleAsync).WithName("ListPickerQueue").Produces<OrderResponse[]>(); return group;
    }

    private static async Task<IResult> HandleAsync(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var activeShift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
        if (activeShift is null) return Results.Ok(Array.Empty<OrderResponse>());
        return Results.Ok((await db.Orders.Include(order => order.Lines)
            .Where(order => (order.Status == OrderStatus.Placed || order.Status == OrderStatus.Picking || order.Status == OrderStatus.Picked || order.Status == OrderStatus.Packed || order.Status == OrderStatus.ReadyForPickup || order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.ArrivedAtStore)
                && order.StoreId == activeShift.StoreId
                && order.PickerId == actor)
            .OrderByDescending(order => order.IsPriority).ThenBy(order => order.CreatedAt).ToArrayAsync(ct)).Select(OrderResponse.From).ToArray());
    }
}

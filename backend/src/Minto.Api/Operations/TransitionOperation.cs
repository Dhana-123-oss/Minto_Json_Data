using System.Security.Claims;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Minto.Api.Commerce.Orders;
using Minto.Domain;
using Minto.Application.Features.Orders.Commands;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Operations;

/// <summary>Role-scoped operational state changes for picker and rider workflows.</summary>
public static class TransitionOperation
{
    public static IEndpointRouteBuilder MapTransitionOperation(this IEndpointRouteBuilder group)
    {
        group.MapPost("/orders/{id:guid}/transition", HandleAsync)
            .Produces<OrderResponse>()
            .ProducesProblem(400).ProducesProblem(403).ProducesProblem(404);
        return group;
    }

    private static async Task<IResult> HandleAsync(Guid id, TransitionOrderRequest request,
        ClaimsPrincipal user, IMediator mediator, MintoDbContext db, CancellationToken ct)
    {
        var role = user.FindFirstValue(ClaimTypes.Role);
        var allowed = role switch
        {
            "Picker" => request.Status is OrderStatus.Picking or OrderStatus.Picked or OrderStatus.Packed or OrderStatus.ReadyForPickup,
            "Rider" => request.Status is OrderStatus.Assigned or OrderStatus.Accepted or OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.FailedDelivery or OrderStatus.ReturningToStore,
            "Admin" => true,
            _ => false
        };
        if (!allowed) return Results.Forbid();
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        if (role == "Picker")
        {
            var shift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
            if (shift is null) return Results.Conflict(new { error = "Check in to a store before working on orders." });
            var candidate = await db.Orders.FindAsync([id], ct);
            if (candidate is null) return Results.NotFound();
            if (candidate.StoreId != shift.StoreId) return Results.Forbid();
            if (request.Status == OrderStatus.Picked && await db.Replacements.AnyAsync(x => x.OrderId == id && x.Status == ReplacementStatus.Proposed, ct))
                return Results.Conflict(new { error = "A customer replacement decision is still pending." });
        }
        if (role == "Rider" && request.Status == OrderStatus.Assigned &&
            !await db.Riders.AnyAsync(rider => rider.Id == actor && rider.IsOnline && !rider.IsSuspended, ct))
            return Results.Conflict(new { error = "Go online before accepting a new delivery assignment." });
        var order = await mediator.Send(new TransitionOrderCommand(id, request.Status, actor, request.PickupCode, request.Note), ct);
        var response = OrderResponse.From(order);
        return Results.Ok(user.IsInRole("Rider") ? response with { PickupCode = null } : response);
    }
}

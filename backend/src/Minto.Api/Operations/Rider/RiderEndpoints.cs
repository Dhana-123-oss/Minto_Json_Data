using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Api.Data;
using Minto.Api.Domain;

namespace Minto.Api.Operations.Rider;

/// <summary>Rider workflow routes.</summary>
public static class RiderEndpoints
{
    /// <summary>Maps rider queue operations.</summary>
    public static IEndpointRouteBuilder MapRiderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations/rider").WithTags("Rider").RequireAuthorization("Rider");
        group.MapListRiderQueue();
        group.MapTransitionOperation();
        group.MapPost("/orders/{id:guid}/reject", RejectAssignment).WithName("RejectRiderAssignment").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        return app;
    }

    private static async Task<IResult> RejectAssignment(Guid id, RiderRejectBody body, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (!user.IsInRole("Admin") && order.RiderId != actor) return Results.Forbid();
        if (order.Status != OrderStatus.Assigned)
            return Results.Conflict(new { error = "Only an assigned order can be rejected." });
        order.Status = OrderStatus.ReadyForPickup;
        order.RiderId = null;
        db.OrderEvents.Add(new OrderEvent { OrderId = order.Id, Status = "ReadyForPickup", ActorId = actor ?? "unknown", Note = string.IsNullOrWhiteSpace(body.Reason) ? "Rider declined assignment" : body.Reason.Trim() });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { order.Id, Status = order.Status.ToString(), Requeued = true });
    }
}

public sealed record RiderRejectBody(string? Reason);

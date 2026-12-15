using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Api.Commerce.Orders;
using Minto.Domain;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Operations.Picker;

/// <summary>Picker workflow routes.</summary>
public static class PickerEndpoints
{
    /// <summary>Maps picker queue operations.</summary>
    public static IEndpointRouteBuilder MapPickerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations/picker").WithTags("Picker").RequireAuthorization("Picker"); group.MapListPickerQueue(); group.MapTransitionOperation();
        group.MapGet("/available", async Task<IResult> (MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var shift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
            if (shift is null) return Results.Ok(Array.Empty<OrderResponse>());
            var orders = await db.Orders.Include(x => x.Lines).Where(x => x.StoreId == shift.StoreId && x.PickerId == null && x.Status == OrderStatus.Placed && !db.AuditEntries.Any(a => a.ActorId == actor && a.Action.StartsWith("Picker rejected order:") && a.Resource == "Order:" + x.Id)).OrderByDescending(x => x.IsPriority).ThenBy(x => x.CreatedAt).ToListAsync(ct);
            return Results.Ok(orders.Select(OrderResponse.From).ToArray());
        });
        group.MapPost("/orders/{id:guid}/claim", async Task<IResult> (Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var shift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
            if (shift is null) return Results.Conflict(new { error = "Check in to a store before claiming an order." });
            var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (order is null) return Results.NotFound();
            if (order.StoreId != shift.StoreId) return Results.Forbid();
            if (order.PickerId is not null || order.Status != OrderStatus.Placed) return Results.Conflict(new { error = "This order has already been assigned." });
            order.PickerId = actor;
            order.Version++;
            db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = order.Status.ToString(), ActorId = actor, Note = "Picker claimed order" });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "This order has already been claimed by another picker." }); }
            return Results.Ok(OrderResponse.From(order));
        });
        group.MapPost("/orders/{id:guid}/reject", async Task<IResult> (Guid id, PickerRejectBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var shift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
            if (shift is null) return Results.Conflict(new { error = "Check in to your store before rejecting an order." });
            var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (order is null) return Results.NotFound();
            if (order.StoreId != shift.StoreId) return Results.Forbid();
            if (order.PickerId is not null || order.Status != OrderStatus.Placed) return Results.Conflict(new { error = "Only unassigned orders can be rejected." });
            if (string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 240) return Results.BadRequest(new { error = "Enter a rejection reason (1–240 characters)." });
            if (!await db.AuditEntries.AnyAsync(a => a.ActorId == actor && a.Action.StartsWith("Picker rejected order:") && a.Resource == $"Order:{id}", ct))
                db.AuditEntries.Add(new AuditEntry { ActorId = actor, Action = $"Picker rejected order: {body.Reason.Trim()}", Resource = $"Order:{id}" });
            order.Version++;
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "This order was claimed by another picker before your decline was saved." }); }
            return Results.Ok(new { orderId = id, status = "RejectedByPicker", reason = body.Reason.Trim() });
        });
        return app;
    }
}

public sealed record PickerRejectBody(string Reason);

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;
using Minto.Domain;

namespace Minto.Api.Features;

public static class WorkspaceEndpoints
{
    public static void MapWorkspaceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/features").RequireAuthorization();
        group.MapGet("/replacement-products", async (MintoDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Products.Where(x => x.IsActive).Select(x => new { x.Id, x.Name }).OrderBy(x => x.Name).ToListAsync(ct)))
            .RequireAuthorization(policy => policy.RequireRole("Picker", "Admin"));
        group.MapGet("/workspace", async (ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var role = user.FindFirstValue(ClaimTypes.Role);
            var orders = db.Orders.Where(x => role == "Picker" ? x.PickerId == actor : x.RiderId == actor);
            return Results.Ok(new {
                actor, role,
                completedOrders = await orders.CountAsync(x => x.Status == OrderStatus.Delivered, ct),
                activeOrders = await orders.CountAsync(x => x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct),
                shifts = await db.StaffShifts.Where(x => x.StaffId == actor).OrderByDescending(x => x.StartsAt).Take(30).ToListAsync(ct),
                rider = await db.Riders.FindAsync([actor], ct),
                applicationStatus = await db.RiderApplications.Where(x => x.RiderId == actor).Select(x => x.Status).FirstOrDefaultAsync(ct),
                documents = await db.KycDocuments.Where(x => x.RiderId == actor).Select(x => new { x.Id, x.Type, x.Status, x.SubmittedAt }).ToListAsync(ct)
            });
        });
        group.MapGet("/orders/{id:guid}/details", async (Guid id, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (order is null) return Results.NotFound();
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = user.IsInRole("Admin") || user.IsInRole("Manager");
            var customer = user.IsInRole("Customer") && order.CustomerId == actor;
            var picker = user.IsInRole("Picker") && (order.PickerId == actor || (order.PickerId == null && order.Status == OrderStatus.Placed));
            var rider = user.IsInRole("Rider") && (order.RiderId == actor || (order.RiderId == null && order.Status == OrderStatus.ReadyForPickup));
            if (!manager && !customer && !picker && !rider) return Results.Forbid();
            var orderResponse = Commerce.Orders.OrderResponse.From(order);
            if (user.IsInRole("Rider")) orderResponse = orderResponse with { PickupCode = null };
            return Results.Ok(new {
                order = orderResponse,
                deliveryOtp = customer && order.RequiresOpenBoxDelivery && order.Status != OrderStatus.Delivered ? order.DeliveryOtp : null,
                quality = await db.QualityChecks.Where(x => x.OrderId == id).OrderByDescending(x => x.CompletedAt).FirstOrDefaultAsync(ct),
                handover = await db.Handovers.Where(x => x.OrderId == id).OrderByDescending(x => x.HandedOverAt).FirstOrDefaultAsync(ct),
                timeline = await db.OrderEvents.Where(x => x.OrderId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct),
                replacements = await db.Replacements.Where(x => x.OrderId == id).ToListAsync(ct),
                refunds = await db.Refunds.Where(x => x.OrderId == id).ToListAsync(ct)
            });
        });
        group.MapGet("/refunds", async (ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = user.IsInRole("Admin") || user.IsInRole("Manager");
            return Results.Ok(await db.Refunds.Where(x => manager || x.CustomerId == actor).ToListAsync(ct));
        });
    }
}

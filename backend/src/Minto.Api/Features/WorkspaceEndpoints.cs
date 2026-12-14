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
        group.MapGet("/replacement-products", async Task<IResult> (MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.IsInRole("Picker") && !await db.StaffShifts.AnyAsync(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn, ct)) return Results.Ok(Array.Empty<object>());
            return Results.Ok(await db.Products.Where(x => x.IsActive).Join(db.Inventory.Where(stock => stock.Available > 0), product => product.Id, stock => stock.ProductId, (product, stock) => new { product.Id, product.Name, product.Unit, stock.Available }).OrderBy(x => x.Name).ToListAsync(ct));
        })
            .RequireAuthorization(policy => policy.RequireRole("Picker", "Admin"));
        group.MapGet("/picker/history", async Task<IResult> (int? skip, int? take, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            if (!user.IsInRole("Picker")) return Results.Forbid();
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var offset = Math.Max(0, skip ?? 0);
            var pageSize = Math.Clamp(take ?? 25, 1, 100);
            var query = db.Orders.Where(x => x.PickerId == actor && x.Status != OrderStatus.Placed && x.Status != OrderStatus.Picking && x.Status != OrderStatus.Cancelled);
            var total = await query.CountAsync(ct);
            var page = await query.Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).Skip(offset).Take(pageSize).ToListAsync(ct);
            var orderIds = page.Select(x => x.Id).ToArray();
            var pickedEvents = await db.OrderEvents.Where(x => orderIds.Contains(x.OrderId) && x.Status == nameof(OrderStatus.Picked)).ToDictionaryAsync(x => x.OrderId, ct);
            var items = page.Select(x => new { x.Id, x.Status, CompletedAt = pickedEvents.GetValueOrDefault(x.Id)?.OccurredAt ?? x.CreatedAt, x.StoreId, ItemCount = x.Lines.Sum(line => line.Quantity), Products = x.Lines.Select(line => new { line.ProductName, line.Quantity, line.PickedQuantity, line.MissingQuantity }).ToArray() }).ToArray();
            return Results.Ok(new { total, skip = offset, take = pageSize, items });
        });
        group.MapGet("/workspace", async (ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var role = user.FindFirstValue(ClaimTypes.Role);
            var orders = db.Orders.Where(x => role == "Picker" ? x.PickerId == actor : x.RiderId == actor);
            var pickerShift = role == "Picker" ? await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct) : null;
            return Results.Ok(new {
                actor, role,
                completedOrders = await orders.CountAsync(x => x.Status == OrderStatus.Delivered, ct),
                activeOrders = await orders.CountAsync(x => x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct),
                shifts = await db.StaffShifts.Where(x => x.StaffId == actor).OrderByDescending(x => x.StartsAt).Take(30).ToListAsync(ct),
                rider = await db.Riders.FindAsync([actor], ct),
                applicationStatus = await db.RiderApplications.Where(x => x.RiderId == actor).Select(x => x.Status).FirstOrDefaultAsync(ct),
                documents = await db.KycDocuments.Where(x => x.RiderId == actor).Select(x => new { x.Id, x.Type, x.Status, x.SubmittedAt }).ToListAsync(ct),
                activeStoreId = pickerShift?.StoreId
            });
        });
        group.MapGet("/orders/{id:guid}/details", async (Guid id, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (order is null) return Results.NotFound();
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = user.IsInRole("Admin") || user.IsInRole("Manager");
            var customer = user.IsInRole("Customer") && order.CustomerId == actor;
            var pickerShift = user.IsInRole("Picker") ? await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct) : null;
            var picker = user.IsInRole("Picker") && pickerShift is not null && order.StoreId == pickerShift.StoreId && (order.PickerId == actor || (order.PickerId == null && order.Status == OrderStatus.Placed));
            var rider = user.IsInRole("Rider") && (order.RiderId == actor || (order.RiderId == null && order.Status == OrderStatus.ReadyForPickup));
            if (!manager && !customer && !picker && !rider) return Results.Forbid();
            var orderResponse = Commerce.Orders.OrderResponse.From(order);
            if (user.IsInRole("Rider")) orderResponse = orderResponse with { PickupCode = null };
            return Results.Ok(new {
                order = orderResponse,
                deliveryOtp = customer && order.RequiresOpenBoxDelivery && order.Status != OrderStatus.Delivered ? order.DeliveryOtp : null,
                quality = await db.QualityChecks.Where(x => x.OrderId == id).OrderByDescending(x => x.CompletedAt).FirstOrDefaultAsync(ct),
                packages = string.IsNullOrWhiteSpace(order.PackagesJson) ? Array.Empty<object>() : System.Text.Json.JsonSerializer.Deserialize<object[]>(order.PackagesJson),
                handover = await db.Handovers.Where(x => x.OrderId == id).OrderByDescending(x => x.HandedOverAt).FirstOrDefaultAsync(ct),
                rider = order.RiderId is null ? null : await db.Riders.Where(x => x.Id == order.RiderId).Select(x => new { x.Id, x.Name, x.Phone }).FirstOrDefaultAsync(ct),
                timeline = await db.OrderEvents.Where(x => x.OrderId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct),
                replacements = await db.Replacements.Where(x => x.OrderId == id).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.OrderLineId, x.ReplacementProductId, ReplacementProductName = db.Products.Where(product => product.Id == x.ReplacementProductId).Select(product => product.Name).FirstOrDefault() ?? "Unknown product", x.Reason, x.Status, x.CreatedAt }).ToListAsync(ct),
                refunds = await db.Refunds.Where(x => x.OrderId == id).ToListAsync(ct)
            });
        });
        group.MapGet("/refunds", async (ClaimsPrincipal user, MintoDbContext db, CancellationToken ct) =>
        {
            var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = user.IsInRole("Admin") || user.IsInRole("Manager");
            var refunds = db.Refunds.Where(x => manager || x.CustomerId == actor).OrderByDescending(x => x.CreatedAt);
            return Results.Ok(await (manager ? refunds.Take(500) : refunds.Take(100)).ToListAsync(ct));
        });
    }
}

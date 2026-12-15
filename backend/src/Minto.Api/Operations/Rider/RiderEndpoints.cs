using System.Security.Claims;
using System.Text.RegularExpressions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Minto.Application.Features.Orders.Commands;
using Minto.Api.Features;
using Minto.Infrastructure.Persistence;
using Minto.Domain;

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
        group.MapGet("/history", RiderHistory).WithName("RiderDeliveryHistory");
        group.MapPost("/orders/{id:guid}/arrival-confirmation", ConfirmStoreArrival).WithName("ConfirmRiderStoreArrival").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        group.MapPost("/orders/{id:guid}/return-confirmation", ConfirmReturnAtStore).WithName("ConfirmRiderReturn");
        group.MapPost("/allocate", AllocateFromStoreQr).WithName("AllocateRiderFromStoreQr").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        group.MapPost("/development-allocate", AllocateDevelopmentOrder).WithName("DevelopmentAllocateRiderOrder").Produces(200).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409);
        group.MapPost("/orders/{id:guid}/pickup-scan", ConfirmPackageQr).WithName("ConfirmRiderPackageQr").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        group.MapPost("/orders/{id:guid}/reject", RejectAssignment).WithName("RejectRiderAssignment").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        return app;
    }

    private static async Task<IResult> RiderHistory(MintoDbContext db, ClaimsPrincipal user, int? skip, int? take, CancellationToken ct)
    {
        var riderId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var offset = Math.Max(0, skip ?? 0); var pageSize = Math.Clamp(take ?? 50, 1, 100);
        var query = db.Orders.Where(x => x.RiderId == riderId && (x.Status == OrderStatus.Delivered || x.Status == OrderStatus.FailedDelivery || x.Status == OrderStatus.ReturningToStore || x.Status == OrderStatus.ReturnedToStore || x.Status == OrderStatus.Cancelled));
        var total = await query.CountAsync(ct);
        var orders = await query.Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).Skip(offset).Take(pageSize).ToListAsync(ct);
        var ids = orders.Select(x => x.Id).ToArray();
        var events = await db.OrderEvents.Where(x => ids.Contains(x.OrderId)).OrderBy(x => x.OccurredAt).ToListAsync(ct);
        return Results.Ok(new { total, skip = offset, take = pageSize, items = orders.Select(order => new { order = Minto.Api.Commerce.Orders.OrderResponse.From(order) with { PickupCode = null }, riderPay = order.RiderPay, events = events.Where(x => x.OrderId == order.Id).Select(x => new { x.Status, x.Note, x.OccurredAt }).ToArray() }).ToArray() });
    }

    private static async Task<IResult> ConfirmReturnAtStore(Guid id, ReturnConfirmationBody body, ClaimsPrincipal user, MintoDbContext db, IMediator mediator, CancellationToken ct)
    {
        var riderId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(riderId)) return Results.Forbid();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (order.RiderId != riderId) return Results.Forbid();
        if (order.Status != OrderStatus.ReturningToStore) return Results.Conflict(new { error = "Start the return-to-store step before confirming this return." });
        if (body.Latitude is < -90 or > 90 || body.Longitude is < -180 or > 180) return Results.BadRequest(new { error = "Share a valid current location to confirm the return." });
        if (!Guid.TryParse(order.StoreId, out var storeId)) return Results.Conflict(new { error = "This order has no valid pickup store." });
        var store = await db.Stores.FindAsync([storeId], ct); if (store is null) return Results.Conflict(new { error = "The pickup store could not be found." });
        var distanceKm = DistanceKm((double)store.Latitude, (double)store.Longitude, (double)body.Latitude, (double)body.Longitude);
        if (distanceKm > 0.5) return Results.Conflict(new { error = "Move within 500 metres of the pickup store before confirming the returned package." });
        var returned = await mediator.Send(new TransitionOrderCommand(id, OrderStatus.ReturnedToStore, riderId!, null, "Package returned to pickup store; location verified."), ct);
        return Results.Ok(Minto.Api.Commerce.Orders.OrderResponse.From(returned) with { PickupCode = null });
    }

    private static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double radius = 6371; var dLat = (lat2 - lat1) * Math.PI / 180; var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return radius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static async Task<IResult> ConfirmStoreArrival(Guid id, StoreArrivalBody body, ClaimsPrincipal user, MintoDbContext db, IMediator mediator, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor)) return Results.Forbid();
        if (body.Latitude is < -90 or > 90 || body.Longitude is < -180 or > 180) return Results.BadRequest(new { error = "Share a valid current location to confirm store arrival." });
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (order.RiderId != actor) return Results.Forbid();
        if (order.Status != OrderStatus.Accepted) return Results.Conflict(new { error = "Accept the delivery before confirming arrival at its pickup store." });
        if (!Guid.TryParse(order.StoreId, out var storeId)) return Results.Conflict(new { error = "This order has no valid pickup store." });
        var store = await db.Stores.FindAsync([storeId], ct);
        if (store is null) return Results.Conflict(new { error = "The pickup store could not be found." });
        var distanceKm = DistanceKm((double)store.Latitude, (double)store.Longitude, (double)body.Latitude, (double)body.Longitude);
        if (distanceKm > 0.5) return Results.Conflict(new { error = "Move within 500 metres of the pickup store before confirming arrival." });
        var note = $"Rider confirmed store arrival at {body.Latitude:F6},{body.Longitude:F6}; {distanceKm * 1000:F0}m from store.";
        var arrived = await mediator.Send(new TransitionOrderCommand(id, OrderStatus.ArrivedAtStore, actor, null, note), ct);
        return Results.Ok(Minto.Api.Commerce.Orders.OrderResponse.From(arrived) with { PickupCode = null });
    }

    private static async Task<IResult> AllocateDevelopmentOrder(DevelopmentAllocateBody body, ClaimsPrincipal user, MintoDbContext db, IMediator mediator, Microsoft.AspNetCore.Hosting.IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!environment.IsDevelopment()) return Results.NotFound();
        if (body.Code != "123456") return Results.BadRequest(new { error = "Enter the local development code 123456." });
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var rider = await db.Riders.SingleOrDefaultAsync(item => item.Id == actor, ct);
        if (rider is null || rider.KycStatus != ReviewStatus.Approved || rider.IsSuspended || !rider.IsOnline)
            return Results.Conflict(new { error = "An online, KYC approved rider profile is required to receive an order." });
        if (await db.Orders.AnyAsync(order => order.RiderId == actor &&
            (order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.ArrivedAtStore || order.Status == OrderStatus.OutForDelivery || order.Status == OrderStatus.FailedDelivery || order.Status == OrderStatus.ReturningToStore), ct))
            return Results.Conflict(new { error = "Finish your current delivery before requesting another order." });

        var readyOrders = await db.Orders.Include(item => item.Lines)
            .Where(item => item.Status == OrderStatus.ReadyForPickup && item.RiderId == null && item.StoreId != null)
            .OrderBy(item => item.DeliveryDeadline ?? DateTimeOffset.MaxValue).ThenBy(item => item.CreatedAt)
            .ToListAsync(ct);
        var order = readyOrders.FirstOrDefault(item => Guid.TryParse(item.StoreId, out _));
        if (order is null) return Results.Conflict(new { error = "There are no ready orders waiting for a rider." });
        var store = await db.Stores.SingleOrDefaultAsync(item => item.Id.ToString() == order.StoreId && item.IsOpen, ct);
        if (store is null) return Results.Conflict(new { error = "The store for this order is closed or unavailable." });

        rider.AssignmentVersion++;
        try
        {
            var assigned = await mediator.Send(new TransitionOrderCommand(order.Id, OrderStatus.Assigned, actor!, null), ct);
            return Results.Ok(Minto.Api.Commerce.Orders.OrderResponse.From(assigned) with { PickupCode = null });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new { error = "This order was assigned while you were requesting it. Refresh and try again." });
        }
    }

    private static async Task<IResult> ConfirmPackageQr(Guid id, PickupQrBody body, ClaimsPrincipal user, MintoDbContext db, IMediator mediator, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor) || string.IsNullOrWhiteSpace(body.PickupCode)) return Results.BadRequest(new { error = "Enter the six-digit pickup code or scan the QR attached to the assigned package." });
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (order.RiderId != actor) return Results.Forbid();
        if (order.Status != OrderStatus.ArrivedAtStore) return Results.Conflict(new { error = "Confirm arrival at the pickup store before verifying the package." });
        if (order.PickupCode != body.PickupCode) return Results.Conflict(new { error = "This pickup code does not match the assigned order. Check the package label." });

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        Minto.Domain.Order moved;
        try { moved = await mediator.Send(new TransitionOrderCommand(id, OrderStatus.OutForDelivery, actor, body.PickupCode), ct); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "This package was already collected or its assignment changed. Refresh your deliveries." }); }
        var handover = await db.Handovers.SingleOrDefaultAsync(item => item.OrderId == id, ct);
        if (handover is null)
        {
            db.Handovers.Add(new Handover { OrderId = id, PickerId = moved.PickerId ?? "store", RiderId = actor, PickupOtp = body.PickupCode });
            await db.SaveChangesAsync(ct);
        }
        else if (handover.RiderId != actor || handover.PickupOtp != body.PickupCode)
        {
            return Results.Conflict(new { error = "The store handoff record does not match this rider or package." });
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Results.Ok(Minto.Api.Commerce.Orders.OrderResponse.From(moved) with { PickupCode = null });
    }

    private static async Task<IResult> AllocateFromStoreQr(StoreAllocationBody body, ClaimsPrincipal user, MintoDbContext db, IMediator mediator, CancellationToken ct)
    {
        var actor = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor) || !Guid.TryParse(body.StoreId, out var storeId) || !Regex.IsMatch(body.Token ?? "", "^[A-Fa-f0-9]{48}$"))
            return Results.BadRequest(new { error = "Scan the live Minto store allocation QR." });

        var rider = await db.Riders.SingleOrDefaultAsync(item => item.Id == actor, ct);
        if (rider is null || rider.KycStatus != ReviewStatus.Approved || rider.IsSuspended || !rider.IsOnline)
            return Results.Conflict(new { error = "An online, KYC approved rider profile is required to receive an order." });
        if (await db.Orders.AnyAsync(order => order.RiderId == actor &&
            (order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.ArrivedAtStore || order.Status == OrderStatus.OutForDelivery || order.Status == OrderStatus.FailedDelivery || order.Status == OrderStatus.ReturningToStore), ct))
            return Results.Conflict(new { error = "Finish your current delivery before scanning for another order." });

        var hash = StoreAllocationQrEndpoints.Hash(body.Token!);
        var code = await db.StoreAllocationCodes.SingleOrDefaultAsync(item => item.StoreId == storeId && item.TokenHash == hash && item.ExpiresAt > DateTimeOffset.UtcNow, ct);
        if (code is null) return Results.Conflict(new { error = "This store QR has expired or was already used. Ask the store to refresh it." });
        var store = await db.Stores.SingleOrDefaultAsync(item => item.Id == storeId && item.IsOpen, ct);
        if (store is null) return Results.Conflict(new { error = "This store is closed or unavailable." });
        if (rider.StoreId is not null && rider.StoreId != storeId.ToString()) return Results.Conflict(new { error = "This store is outside your assigned service zone. Contact operations if your assignment is incorrect." });
        var order = await db.Orders.Include(item => item.Lines)
            .Where(item => item.Status == OrderStatus.ReadyForPickup && item.RiderId == null && item.StoreId == storeId.ToString())
            .OrderBy(item => item.DeliveryDeadline ?? DateTimeOffset.MaxValue).ThenBy(item => item.CreatedAt)
            .FirstOrDefaultAsync(ct);
        // A profile concurrency token serializes concurrent QR scans by the same rider.
        rider.AssignmentVersion++;
        if (!await db.StaffShifts.AnyAsync(x => x.StaffId == actor && x.Role == "Rider" && x.StoreId == storeId.ToString() && x.Status == AttendanceStatus.CheckedIn, ct))
            db.StaffShifts.Add(new StaffShift { StaffId = actor, Role = "Rider", StoreId = storeId.ToString(), StartsAt = DateTimeOffset.UtcNow, EndsAt = DateTimeOffset.UtcNow.AddHours(12), Status = AttendanceStatus.CheckedIn });
        if (order is null)
        {
            try
            {
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { checkInConfirmed = true, orderAssigned = false, storeId = storeId.ToString(), store.Name });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict(new { error = "Your store check-in changed while scanning. Refresh and scan the live store QR again." });
            }
        }
        db.StoreAllocationCodes.Remove(code);
        try
        {
            var assigned = await mediator.Send(new TransitionOrderCommand(order.Id, OrderStatus.Assigned, actor, null), ct);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { checkInConfirmed = true, orderAssigned = true, order = Minto.Api.Commerce.Orders.OrderResponse.From(assigned) with { PickupCode = null } });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict(new { error = "This assignment changed while you were scanning. Refresh and scan the current store QR again." });
        }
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
        order.Version++;
        db.OrderEvents.Add(new OrderEvent { OrderId = order.Id, Status = "ReadyForPickup", ActorId = actor ?? "unknown", Note = string.IsNullOrWhiteSpace(body.Reason) ? "Rider declined assignment" : body.Reason.Trim() });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "This order was already assigned or changed. Refresh the store queue." }); }
        return Results.Ok(new { order.Id, Status = order.Status.ToString(), Requeued = true });
    }
}

public sealed record RiderRejectBody(string? Reason);
public sealed record StoreArrivalBody(decimal Latitude, decimal Longitude);
public sealed record StoreAllocationBody(string? StoreId, string? Token);
public sealed record DevelopmentAllocateBody(string? Code);
public sealed record PickupQrBody(string? PickupCode);
public sealed record ReturnConfirmationBody(decimal Latitude, decimal Longitude);

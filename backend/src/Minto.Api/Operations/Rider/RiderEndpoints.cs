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
        group.MapPost("/allocate", AllocateFromStoreQr).WithName("AllocateRiderFromStoreQr").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        group.MapPost("/development-allocate", AllocateDevelopmentOrder).WithName("DevelopmentAllocateRiderOrder").Produces(200).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409);
        group.MapPost("/orders/{id:guid}/pickup-scan", ConfirmPackageQr).WithName("ConfirmRiderPackageQr").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        group.MapPost("/orders/{id:guid}/reject", RejectAssignment).WithName("RejectRiderAssignment").Produces(200).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        return app;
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
            (order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.OutForDelivery), ct))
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
        if (order.Status != OrderStatus.Accepted) return Results.Conflict(new { error = "Only an accepted delivery can be collected from the store." });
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
            (order.Status == OrderStatus.Assigned || order.Status == OrderStatus.Accepted || order.Status == OrderStatus.OutForDelivery), ct))
            return Results.Conflict(new { error = "Finish your current delivery before scanning for another order." });

        var hash = StoreAllocationQrEndpoints.Hash(body.Token!);
        var code = await db.StoreAllocationCodes.SingleOrDefaultAsync(item => item.StoreId == storeId && item.TokenHash == hash && item.ExpiresAt > DateTimeOffset.UtcNow, ct);
        if (code is null) return Results.Conflict(new { error = "This store QR has expired or was already used. Ask the store to refresh it." });
        var store = await db.Stores.SingleOrDefaultAsync(item => item.Id == storeId && item.IsOpen, ct);
        if (store is null) return Results.Conflict(new { error = "This store is closed or unavailable." });
        var order = await db.Orders.Include(item => item.Lines)
            .Where(item => item.Status == OrderStatus.ReadyForPickup && item.RiderId == null && item.StoreId == storeId.ToString())
            .OrderBy(item => item.DeliveryDeadline ?? DateTimeOffset.MaxValue).ThenBy(item => item.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (order is null) return Results.Conflict(new { error = "There are no ready orders waiting for a rider at this store." });

        // A profile concurrency token serializes concurrent QR scans by the same rider.
        rider.AssignmentVersion++;
        db.StoreAllocationCodes.Remove(code);
        try
        {
            var assigned = await mediator.Send(new TransitionOrderCommand(order.Id, OrderStatus.Assigned, actor, null), ct);
            return Results.Ok(Minto.Api.Commerce.Orders.OrderResponse.From(assigned) with { PickupCode = null });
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
public sealed record StoreAllocationBody(string? StoreId, string? Token);
public sealed record DevelopmentAllocateBody(string? Code);
public sealed record PickupQrBody(string? PickupCode);

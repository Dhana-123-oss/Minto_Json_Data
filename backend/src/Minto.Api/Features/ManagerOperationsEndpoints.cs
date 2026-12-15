using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;
using Minto.Api.Identity;

namespace Minto.Api.Features;

public static class ManagerOperationsEndpoints
{
    public static IEndpointRouteBuilder MapManagerOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/manager").WithTags("Store Manager").RequireAuthorization();
        g.AddEndpointFilter(ManagerStoreScopeEndpointFilter.InvokeAsync);
        g.AddEndpointFilter(new RolePermissionEndpointFilter());
        g.MapGet("/orders", Orders); g.MapGet("/handovers", Handovers); g.MapGet("/riders", Riders);
        g.MapGet("/reports", Reports); g.MapGet("/cancellations", Cancellations); g.MapGet("/sla", Sla);
        g.MapGet("/alerts", Alerts); g.MapGet("/staff", Staff); g.MapGet("/staff/directory", StaffDirectory);
        g.MapGet("/inventory/movements", Movements); g.MapPut("/inventory/{productId:guid}", AdjustStock);
        g.MapPost("/receipts", Receive); g.MapPost("/damaged-stock", Damaged);
        g.MapPost("/orders/{id:guid}/cancel", CancelOrder);
        g.MapPost("/orders/{id:guid}/accept", AcceptOrder);
        g.MapPost("/sla/{id:guid}/escalate", EscalateSla); g.MapPost("/sla/{id:guid}/acknowledge", AcknowledgeSla);
        g.MapPost("/transfers/{id:guid}/dispatch", DispatchTransfer); g.MapPost("/transfers/{id:guid}/receive", ReceiveTransfer); g.MapPost("/transfers/{id:guid}/reject", RejectTransfer);
        g.MapPost("/staff/accounts", CreateStaffAccount); g.MapPut("/staff/accounts/{id:guid}", UpdateStaffAccount); g.MapDelete("/staff/accounts/{id:guid}", DeactivateStaffAccount);
        g.MapDelete("/staff/assignments/{id:guid}", RemoveStaff);
        g.MapPut("/riders/{id}/store", AssignRiderStore);
        g.MapPut("/shifts/{id:guid}", UpdateShift); g.MapDelete("/shifts/{id:guid}", DeleteShift);
        g.MapPut("/products/{id:guid}/availability", Availability);
        g.MapPost("/orders/{id:guid}/assignment", AssignPicker); g.MapGet("/packing", Packing); g.MapPost("/orders/{id:guid}/packing-review", PackingReview);
        g.MapGet("/batches", Batches); g.MapPost("/batches", CreateBatch); g.MapPut("/batches/{id:guid}", UpdateBatch); g.MapDelete("/batches/{id:guid}", DeleteBatch);
        g.MapGet("/prices", Prices); g.MapPut("/prices/{productId:guid}", SetPrice); g.MapDelete("/prices/{productId:guid}", RemovePrice);
        g.MapGet("/capacity", Capacity); g.MapPut("/capacity", SetCapacity); g.MapGet("/audit", Audit);
        return app;
    }
    static bool Allowed(ClaimsPrincipal u) => u.IsInRole("Manager") && !string.IsNullOrWhiteSpace(u.FindFirstValue("store_id"));
    static bool CanManageStore(ClaimsPrincipal u, string? storeId) => Allowed(u) && !string.IsNullOrWhiteSpace(storeId) && string.Equals(u.FindFirstValue("store_id"), storeId, StringComparison.OrdinalIgnoreCase);
    static string Actor(ClaimsPrincipal u) => u.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
    static IQueryable<Order> ByStore(MintoDbContext db, string? storeId) => string.IsNullOrWhiteSpace(storeId) ? db.Orders : db.Orders.Where(x => x.StoreId == storeId);

    static async Task<IResult> Orders(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var orders = await ByStore(db, storeId).Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).Take(250).ToListAsync(ct);
        var ids = orders.Select(x => x.Id).ToArray();
        var handovers = await db.Handovers.Where(x => ids.Contains(x.OrderId)).ToDictionaryAsync(x => x.OrderId, ct);
        return Results.Ok(orders.Select(x => new { x.Id, x.StoreId, x.Status, x.CreatedAt, x.DeliveryDeadline, x.IsPriority, x.PickerId, x.RiderId, x.Total, Lines = x.Lines.Select(l => new { l.Id, l.ProductName, l.Quantity, l.PickedQuantity, l.MissingQuantity }), Handover = handovers.GetValueOrDefault(x.Id), QualityCheck = db.QualityChecks.Where(q => q.OrderId == x.Id).OrderByDescending(q => q.CompletedAt).FirstOrDefault(), x.PackagesJson }));
    }
    static async Task<IResult> Handovers(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var orders = await ByStore(db, storeId).Where(o => o.Status == OrderStatus.ReadyForPickup || o.Status == OrderStatus.Accepted || o.Status == OrderStatus.ArrivedAtStore || o.Status == OrderStatus.OutForDelivery).OrderByDescending(o => o.CreatedAt).Take(250).ToListAsync(ct);
        var ids = orders.Select(o => o.Id).ToArray(); var rows = await db.Handovers.Where(h => ids.Contains(h.OrderId)).ToDictionaryAsync(h => h.OrderId, ct);
        return Results.Ok(orders.Select(o => new { id = o.Id, orderId = o.Id, pickerId = rows.GetValueOrDefault(o.Id)?.PickerId ?? o.PickerId, riderId = rows.GetValueOrDefault(o.Id)?.RiderId ?? o.RiderId, handedOverAt = rows.GetValueOrDefault(o.Id)?.HandedOverAt, status = o.Status.ToString(), handoverComplete = rows.ContainsKey(o.Id) }));
    }
    static async Task<IResult> AssignPicker(Guid id, AssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct); if (order is null) return Results.NotFound();
        if (!string.IsNullOrWhiteSpace(body.StoreId) && order.StoreId != body.StoreId) return Results.Forbid();
        if (body.PickerId is not null && !await db.StaffAssignments.AnyAsync(x => x.StaffId == body.PickerId && x.StoreId == order.StoreId && x.Role == "Picker" && x.Active, ct)) return Results.BadRequest(new { error = "Select an active picker assigned to this store." });
        if (order.Status != OrderStatus.Placed && order.Status != OrderStatus.Picking) return Results.Conflict(new { error = "Picker assignment is only available before picking is complete." });
        order.PickerId = body.PickerId; order.IsPriority = body.IsPriority; if (body.DeliveryDeadline is not null) order.DeliveryDeadline = body.DeliveryDeadline;
        db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = order.Status.ToString(), ActorId = Actor(user), Note = "Store manager updated picker assignment and order priority." });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Order picker, priority, or deadline updated", Resource = $"Order:{id};Store:{order.StoreId};Picker:{order.PickerId};Priority:{order.IsPriority};Deadline:{order.DeliveryDeadline}" });
        await db.SaveChangesAsync(ct); return Results.Ok(order);
    }
    static async Task<IResult> Packing(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var orders = await ByStore(db, storeId).Where(x => x.Status == OrderStatus.Picked || x.Status == OrderStatus.Packed || x.Status == OrderStatus.ReadyForPickup).Include(x => x.Lines).OrderBy(x => x.DeliveryDeadline).Take(250).ToListAsync(ct);
        return Results.Ok(orders.Select(o => new { o.Id, o.Status, o.PickerId, o.CreatedAt, o.PackagesJson, Lines = o.Lines.Select(l => new { l.ProductName, l.Quantity, l.PickedQuantity, l.MissingQuantity }), QualityCheck = db.QualityChecks.Where(q => q.OrderId == o.Id).OrderByDescending(q => q.CompletedAt).FirstOrDefault() }));
    }
    static async Task<IResult> PackingReview(Guid id, PackingReviewBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct); if (order is null) return Results.NotFound();
        if (order.Status != OrderStatus.Picked && order.Status != OrderStatus.Packed) return Results.Conflict(new { error = "Only orders being prepared can be reviewed." });
        if (body.Passed && (string.IsNullOrWhiteSpace(order.PackagesJson) || !await db.QualityChecks.AnyAsync(q => q.OrderId == id && q.FreshnessPassed && q.DamageFree && q.PackingComplete, ct))) return Results.Conflict(new { error = "Picker packing checklist and quality check must pass before supervisor approval." });
        db.PackingReviews.Add(new PackingReview { OrderId = id, ReviewerId = Actor(user), Passed = body.Passed, Note = body.Note?.Trim() ?? "" });
        if (body.Passed) { order.Status = OrderStatus.ReadyForPickup; order.PickupCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString(); order.Version++; db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = order.Status.ToString(), ActorId = Actor(user), Note = "Store supervisor approved packing." }); db.Outbox.Add(new OutboxMessage { EventType = "OrderReadyForPickup", Payload = System.Text.Json.JsonSerializer.Serialize(new { orderId = id, storeId = order.StoreId }) }); if (order.PickerId is not null) db.Notifications.Add(new Notification { UserId = order.PickerId, Title = "Packing approved", Message = $"Order {id} passed store supervision and is ready for rider handover.", Type = "OrderWorkflow" }); }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = body.Passed ? "Packing supervision passed" : "Packing supervision flagged", Resource = $"Order:{id};Store:{order.StoreId};Note:{body.Note?.Trim()}" });
        await db.SaveChangesAsync(ct); return Results.Ok(new { order.Id, passed = body.Passed, body.Note, reviewedAt = DateTimeOffset.UtcNow });
    }
    static async Task<IResult> Riders(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !Allowed(user) ? Results.Forbid() : Results.Ok(await db.Riders.Where(x => x.StoreId == user.FindFirstValue("store_id")).OrderBy(x => x.Name).ToListAsync(ct));
    static async Task<IResult> AssignRiderStore(string id, RiderStoreBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); if (body.StoreId is not null && !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct)) return Results.BadRequest(new { error = "Select a valid store." }); var rider = await db.Riders.FindAsync([id], ct); if (rider is null) return Results.NotFound(); rider.StoreId = body.StoreId; rider.AssignmentVersion++; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Delivery partner store assignment updated", Resource = $"Rider:{id};Store:{body.StoreId ?? "Unassigned"}" }); await db.SaveChangesAsync(ct); return Results.Ok(rider); }
    static async Task<IResult> Staff(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !CanManageStore(user, storeId) ? Results.Forbid() : Results.Ok(await db.StaffMembers.Where(x => storeId == null || x.StoreId == storeId).OrderBy(x => x.Name).Select(x => new { x.Id, staffId = x.UserId, x.Name, x.Email, x.Role, x.StoreId, x.Active, x.CreatedAt, accountActive = db.IdentityAccounts.Where(a => a.Id == x.UserId).Select(a => (bool?)a.Active).FirstOrDefault() ?? x.Active, phone = db.IdentityAccounts.Where(a => a.Id == x.UserId).Select(a => a.Phone).FirstOrDefault() }).ToListAsync(ct));
    static async Task<IResult> StaffDirectory(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !CanManageStore(user, storeId) ? Results.Forbid() : Results.Ok(await db.IdentityAccounts.Where(x => x.Role != "Manager" && (storeId == null || x.StoreId == storeId)).OrderBy(x => x.Name).Select(x => new { staffId = x.Id, name = x.Name, email = x.Email, accountRole = x.Role, assigned = x.Active }).ToListAsync(ct));
    static async Task<IResult> Batches(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !Allowed(user) ? Results.Forbid() : string.IsNullOrWhiteSpace(storeId) ? Results.Ok(Array.Empty<object>()) : Results.Ok(await db.InventoryBatches.Where(x => x.StoreId == storeId).Join(db.Products, b => b.ProductId, p => p.Id, (b,p) => new { b.Id, b.ProductId, ProductName = p.Name, b.StoreId, b.Quantity, b.ReorderAt, b.ExpiryDate }).OrderBy(x => x.ExpiryDate).ToListAsync(ct));
    static async Task<IResult> CreateBatch(BatchBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (body.Quantity < 0 || body.ReorderAt < 0) return Results.BadRequest(new { error = "Quantity and reorder point must be zero or more." });
        if (!await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || !await db.Products.AnyAsync(x => x.Id == body.ProductId, ct)) return Results.BadRequest(new { error = "Select an existing store and product." });
        if (body.ExpiryDate is not null && body.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow)) return Results.BadRequest(new { error = "Expiry date cannot be in the past." });
        var batch = new InventoryBatch { ProductId = body.ProductId, StoreId = body.StoreId, Quantity = body.Quantity, ReorderAt = body.ReorderAt, ExpiryDate = body.ExpiryDate };
        db.InventoryBatches.Add(batch); var stock = await db.StoreInventory.FindAsync([body.ProductId, body.StoreId], ct); if (stock is null) { stock = new StoreInventoryItem { ProductId = body.ProductId, StoreId = body.StoreId }; db.StoreInventory.Add(stock); } stock.Available += body.Quantity; stock.Version++;
        db.StockMovements.Add(new StockMovement { ProductId = body.ProductId, StoreId = body.StoreId, Type = "Batch received", QuantityDelta = body.Quantity, Reason = "Batch created", ActorId = Actor(user), Reference = batch.Id.ToString() });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Inventory batch created", Resource = $"Batch:{batch.Id};Product:{batch.ProductId};Store:{batch.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/manager/batches/{batch.Id}", batch);
    }
    static async Task<IResult> UpdateBatch(Guid id, BatchBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var batch = await db.InventoryBatches.FindAsync([id], ct); if (batch is null) return Results.NotFound();
        if (body.Quantity < 0 || body.ReorderAt < 0 || body.ProductId != batch.ProductId || body.StoreId != batch.StoreId) return Results.BadRequest(new { error = "Batch identity cannot change and quantities must be non-negative." });
        var stock = await db.StoreInventory.FindAsync([batch.ProductId, batch.StoreId], ct); if (stock is null) return Results.Conflict(new { error = "Store inventory is not initialized." }); stock.Available += body.Quantity - batch.Quantity; if (stock.Available < 0) return Results.Conflict(new { error = "Batch quantity cannot be reduced below the available stock balance." }); stock.Version++;
        if (body.Quantity != batch.Quantity) db.StockMovements.Add(new StockMovement { ProductId = batch.ProductId, StoreId = batch.StoreId, Type = "Batch adjustment", QuantityDelta = body.Quantity - batch.Quantity, Reason = "Batch quantity edited", ActorId = Actor(user), Reference = id.ToString() });
        batch.Quantity = body.Quantity; batch.ReorderAt = body.ReorderAt; batch.ExpiryDate = body.ExpiryDate;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Inventory batch updated", Resource = $"Batch:{id};Product:{batch.ProductId};Store:{batch.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(batch);
    }
    static async Task<IResult> DeleteBatch(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var batch = await db.InventoryBatches.FindAsync([id], ct); if (batch is null) return Results.NotFound();
        var stock = await db.StoreInventory.FindAsync([batch.ProductId, batch.StoreId], ct); if (stock is null || stock.Available < batch.Quantity) return Results.Conflict(new { error = "Batch quantity exceeds available branch stock." }); stock.Available -= batch.Quantity; stock.Version++;
        db.StockMovements.Add(new StockMovement { ProductId = batch.ProductId, StoreId = batch.StoreId, Type = "Batch removed", QuantityDelta = -batch.Quantity, Reason = "Batch deleted", ActorId = Actor(user), Reference = id.ToString() });
        db.InventoryBatches.Remove(batch); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Inventory batch deleted", Resource = $"Batch:{id};Product:{batch.ProductId};Store:{batch.StoreId}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> Prices(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !Allowed(user) ? Results.Forbid() : string.IsNullOrWhiteSpace(storeId) ? Results.Ok(Array.Empty<object>()) : Results.Ok(await db.StoreProductPrices.Where(x => x.StoreId == storeId).Join(db.Products, x => x.ProductId, p => p.Id, (x,p) => new { x.ProductId, ProductName = p.Name, x.StoreId, x.Price, x.Reason, x.AuthorizedBy, x.UpdatedAt }).ToListAsync(ct));
    static async Task<IResult> SetPrice(Guid productId, PriceBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (body.Price < 0 || string.IsNullOrWhiteSpace(body.Reason)) return Results.BadRequest(new { error = "Enter a non-negative price and authorization reason." });
        if (!await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || !await db.Products.AnyAsync(x => x.Id == productId, ct)) return Results.NotFound();
        var item = await db.StoreProductPrices.FindAsync([productId, body.StoreId], ct);
        if (item is null) { item = new StoreProductPrice { ProductId = productId, StoreId = body.StoreId, Price = body.Price, Reason = body.Reason.Trim(), AuthorizedBy = Actor(user) }; db.StoreProductPrices.Add(item); }
        else { item.Price = body.Price; item.Reason = body.Reason.Trim(); item.AuthorizedBy = Actor(user); item.UpdatedAt = DateTimeOffset.UtcNow; }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store price authorized", Resource = $"Product:{productId};Store:{body.StoreId};Price:{body.Price};Reason:{body.Reason.Trim()}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> RemovePrice(Guid productId, string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(storeId)) return Results.BadRequest(new { error = "Select a branch before removing a price override." }); var item = await db.StoreProductPrices.FindAsync([productId, storeId], ct); if (item is null) return Results.NotFound();
        db.StoreProductPrices.Remove(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store price override removed", Resource = $"Product:{productId};Store:{storeId}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> Capacity(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(storeId)) return Results.Ok(Array.Empty<object>()); if (!Guid.TryParse(storeId, out var id)) return Results.BadRequest(new { error = "Select a valid branch." });
        var store = await db.Stores.FindAsync([id], ct); if (store is null) return Results.NotFound();
        var active = await db.Orders.CountAsync(x => x.StoreId == storeId && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct);
        return Results.Ok(new { storeId, capacity = store.OrderCapacity, activeOrders = active, availableSlots = Math.Max(0, store.OrderCapacity - active), atCapacity = active >= store.OrderCapacity });
    }
    static async Task<IResult> SetCapacity(CapacityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (body.Capacity < 1 || body.Capacity > 10000) return Results.BadRequest(new { error = "Capacity must be between 1 and 10,000 active orders." });
        if (!Guid.TryParse(body.StoreId, out var id)) return Results.BadRequest(); var store = await db.Stores.FindAsync([id], ct); if (store is null) return Results.NotFound();
        var previous = store.OrderCapacity; store.OrderCapacity = body.Capacity;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Store order capacity changed from {previous} to {body.Capacity}", Resource = $"Store:{body.StoreId}" }); await db.SaveChangesAsync(ct);
        var active = await db.Orders.CountAsync(x => x.StoreId == body.StoreId && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct);
        return Results.Ok(new { storeId = body.StoreId, capacity = store.OrderCapacity, activeOrders = active, availableSlots = Math.Max(0, store.OrderCapacity - active), atCapacity = active >= store.OrderCapacity });
    }
    static async Task<IResult> Audit(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var entries = db.AuditEntries.AsQueryable(); if (!string.IsNullOrWhiteSpace(storeId)) entries = entries.Where(x => x.Resource.Contains(storeId));
        var audit = await entries.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct);
        var ids = string.IsNullOrWhiteSpace(storeId) ? null : await db.Orders.Where(x => x.StoreId == storeId).Select(x => x.Id).ToListAsync(ct);
        var events = db.OrderEvents.AsQueryable(); if (ids is not null) events = events.Where(x => ids.Contains(x.OrderId));
        return Results.Ok(new { audit, orderEvents = await events.OrderByDescending(x => x.OccurredAt).Take(500).ToListAsync(ct) });
    }
    static async Task<IResult> Reports(string? storeId, DateTimeOffset? from, DateTimeOffset? to, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var q = ByStore(db, storeId); if (from is not null) q = q.Where(x => x.CreatedAt >= from); if (to is not null) q = q.Where(x => x.CreatedAt < to);
        var orders = await q.GroupBy(x => x.CreatedAt.Date).Select(g => new { date = g.Key, orders = g.Count(), sales = g.Where(x => x.PaymentCompleted || x.PaymentMethod == "COD").Sum(x => x.Total) }).OrderBy(x => x.date).ToListAsync(ct);
        return Results.Ok(new { totalOrders = await q.CountAsync(ct), deliveredOrders = await q.CountAsync(x => x.Status == OrderStatus.Delivered, ct), sales = await q.Where(x => x.PaymentCompleted || x.PaymentMethod == "COD").SumAsync(x => (decimal?)x.Total, ct) ?? 0, cancelledOrders = await q.CountAsync(x => x.Status == OrderStatus.Cancelled, ct), orders });
    }
    static async Task<IResult> Cancellations(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => !Allowed(user) ? Results.Forbid() : Results.Ok(await ByStore(db, storeId).Where(x => x.Status == OrderStatus.Cancelled).OrderByDescending(x => x.CancelledAt ?? x.CreatedAt).Take(250).Select(x => new { x.Id, x.StoreId, x.CreatedAt, x.CancelledAt, x.Total, x.CustomerId, x.CancellationReason, x.CancelledBy }).ToListAsync(ct));
    static async Task<IResult> Sla(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var now = DateTimeOffset.UtcNow;
        var orders = await ByStore(db, storeId).Where(x => x.DeliveryDeadline != null && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled).OrderBy(x => x.DeliveryDeadline).ToListAsync(ct);
        var titles = orders.Select(x => $"Overdue order {x.Id}").ToArray(); var alerts = await db.Notifications.Where(x => x.Type == "OrderSla" && titles.Contains(x.Title)).ToListAsync(ct);
        return Results.Ok(orders.Select(x => new { x.Id, x.Status, x.CreatedAt, x.DeliveryDeadline, x.PickerId, x.RiderId, overdue = x.DeliveryDeadline < now, escalated = alerts.Any(n => n.Title == $"Overdue order {x.Id}"), acknowledged = alerts.Any(n => n.Title == $"Overdue order {x.Id}" && n.Read) }));
    }
    static async Task<IResult> Alerts(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid();
        var q = db.InventoryBatches.AsQueryable(); if (!string.IsNullOrWhiteSpace(storeId)) q = q.Where(x => x.StoreId == storeId);
        var batches = await q.Where(x => x.ExpiryDate != null && x.ExpiryDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30))).ToListAsync(ct);
        var stockQuery = db.StoreInventory.AsQueryable(); if (!string.IsNullOrWhiteSpace(storeId)) stockQuery = stockQuery.Where(x => x.StoreId == storeId);
        var low = await stockQuery.Join(db.Products, i => i.ProductId, p => p.Id, (i,p) => new { p.Id, p.Name, i.StoreId, i.Available, ReorderAt = db.InventoryBatches.Where(b => b.ProductId == i.ProductId && b.StoreId == i.StoreId).Select(b => (int?)b.ReorderAt).Max() ?? 5 }).Where(x => x.Available <= x.ReorderAt).ToListAsync(ct);
        return Results.Ok(new { lowStock = low, expiring = batches });
    }
    static async Task<IResult> Receive(ReceiptBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var po = await db.PurchaseOrders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == body.PurchaseOrderId, ct);
        if (po is null) return Results.NotFound(); if (po.StoreId != body.StoreId) return Results.Forbid(); if (po.Status == "Received") return Results.Conflict(new { error = "This purchase order has already been received." });
        if (body.Lines is null || body.Lines.Count == 0) return Results.BadRequest(new { error = "Enter received quantities for at least one purchase order line." });
        foreach (var received in body.Lines) { var line = po.Lines.SingleOrDefault(x => x.ProductId == received.ProductId); if (line is null || received.Quantity < 0 || received.Quantity > line.Quantity - line.ReceivedQuantity) return Results.BadRequest(new { error = "Received quantities must be within the outstanding purchase order quantity." });
            if (received.Quantity == 0) continue; var stock = await db.StoreInventory.FindAsync([line.ProductId, body.StoreId], ct); if (stock is null) { stock = new StoreInventoryItem { ProductId = line.ProductId, StoreId = body.StoreId }; db.StoreInventory.Add(stock); }
            stock.Available += received.Quantity; stock.Version++; line.ReceivedQuantity += received.Quantity;
            db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, StoreId = body.StoreId, Type = "Stock received", QuantityDelta = received.Quantity, Reason = "Purchase order receipt", ActorId = Actor(user), Reference = po.Id.ToString() }); }
        po.Status = po.Lines.All(x => x.ReceivedQuantity >= x.Quantity) ? "Received" : "PartiallyReceived"; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Stock receipt recorded ({po.Status})", Resource = $"PurchaseOrder:{po.Id};Store:{po.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(po);
    }
    static async Task<IResult> Damaged(DamagedBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (body.Quantity < 1 || string.IsNullOrWhiteSpace(body.Note)) return Results.BadRequest(new { error = "Enter a positive quantity and damage reason." });
        var stock = await db.StoreInventory.FindAsync([body.ProductId, body.StoreId], ct); if (stock is null) return Results.NotFound(); if (stock.Available < body.Quantity) return Results.Conflict(new { error = "Damaged quantity exceeds available branch stock." });
        stock.Available -= body.Quantity; stock.Version++; db.StockMovements.Add(new StockMovement { ProductId = body.ProductId, StoreId = body.StoreId, Type = "Damaged", QuantityDelta = -body.Quantity, Reason = body.Note.Trim(), ActorId = Actor(user) }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Damaged stock: {body.Quantity} units. {body.Note.Trim()}", Resource = $"Product:{body.ProductId};Store:{body.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(new { stock.ProductId, stock.Available, body.Quantity });
    }
    static async Task<IResult> Availability(Guid id, AvailabilityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); if (!await db.Products.AnyAsync(x => x.Id == id, ct)) return Results.NotFound();
        var setting = await db.StoreProductAvailability.FindAsync([id, body.StoreId], ct); if (setting is null) { setting = new StoreProductAvailability { ProductId = id, StoreId = body.StoreId, Available = body.Available, UpdatedBy = Actor(user) }; db.StoreProductAvailability.Add(setting); } else { setting.Available = body.Available; setting.UpdatedBy = Actor(user); setting.UpdatedAt = DateTimeOffset.UtcNow; }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = body.Available ? "Product made available" : "Product marked unavailable", Resource = $"Product:{id};Store:{body.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(setting);
    }
    static async Task<IResult> CreateStaffAccount(StaffAccountBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanManageStore(user, body.StoreId)) return Results.Forbid();
        var name = body.Name?.Trim(); var email = body.Email?.Trim().ToLowerInvariant(); var role = body.Role?.Trim();
        var phone = NormalizeStaffPhone(body.Phone);
        if (string.IsNullOrWhiteSpace(name) || name.Length is < 2 or > 100 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !StaffRoles.Contains(role) || string.IsNullOrWhiteSpace(body.StoreId) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || string.IsNullOrWhiteSpace(body.Password) || body.Password.Length < 12 || (role == "Picker" && phone is null))
            return Results.BadRequest(new { error = "Enter a valid name, work email, role, store, picker mobile number, and password of at least 12 characters." });
        if (await db.IdentityAccounts.AnyAsync(x => x.Email == email, ct)) return Results.Conflict(new { error = "An account with this email already exists." });
        if (phone is not null && await db.IdentityAccounts.AnyAsync(x => x.Phone == phone, ct)) return Results.Conflict(new { error = "That mobile number is already assigned to an account." });
        if (phone is not null && (phone == "9876543211" || await db.CustomerAccounts.AnyAsync(x => x.Phone == phone, ct) || await db.Riders.AnyAsync(x => x.Phone == phone, ct))) return Results.Conflict(new { error = "That mobile number is already used by another MINTO account." });
        var account = new IdentityAccount { Name = name, Email = email!, PasswordHash = PasswordHashing.Hash(body.Password), Role = role!, Phone = phone, StoreId = body.StoreId };
        var staff = new StaffMember { UserId = account.Id, Name = account.Name, Email = account.Email, Role = account.Role, StoreId = body.StoreId };
        db.IdentityAccounts.Add(account); db.StaffMembers.Add(staff); db.StaffAssignments.Add(new StaffAssignment { StaffId = account.Id, Role = account.Role, StoreId = body.StoreId });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff account created", Resource = $"Staff:{account.Id};Store:{body.StoreId};Role:{account.Role};Email:{account.Email}" });
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/manager/staff/accounts/{staff.Id}", new { staff.Id, staffId = account.Id, account.Name, account.Email, account.Role, account.StoreId, account.Active });
    }
    static async Task<IResult> UpdateStaffAccount(Guid id, StaffAccountBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var staff = await db.StaffMembers.SingleOrDefaultAsync(x => x.Id == id, ct); if (staff is null) return Results.NotFound(); if (!CanManageStore(user, staff.StoreId)) return Results.Forbid();
        var account = await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Id == staff.UserId, ct); if (account is null) return Results.Conflict(new { error = "This employee has no managed login account." });
        var email = body.Email?.Trim().ToLowerInvariant(); var name = body.Name?.Trim(); var role = body.Role?.Trim();
        var phone = NormalizeStaffPhone(body.Phone) ?? account.Phone;
        if (string.IsNullOrWhiteSpace(name) || name.Length is < 2 or > 100 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !StaffRoles.Contains(role) || (role == "Picker" && phone is null)) return Results.BadRequest(new { error = "Enter a valid name, work email, staff role, and picker mobile number." });
        if (await db.IdentityAccounts.AnyAsync(x => x.Id != account.Id && x.Email == email, ct)) return Results.Conflict(new { error = "An account with this email already exists." });
        if (phone is not null && await db.IdentityAccounts.AnyAsync(x => x.Id != account.Id && x.Phone == phone, ct)) return Results.Conflict(new { error = "That mobile number is already assigned to an account." });
        if (phone is not null && (phone == "9876543211" || await db.CustomerAccounts.AnyAsync(x => x.Phone == phone, ct) || await db.Riders.AnyAsync(x => x.Phone == phone, ct))) return Results.Conflict(new { error = "That mobile number is already used by another MINTO account." });
        if (!string.IsNullOrWhiteSpace(body.Password) && body.Password.Length < 12) return Results.BadRequest(new { error = "A replacement password must be at least 12 characters." });
        account.Name = staff.Name = name; account.Email = staff.Email = email!; account.Role = staff.Role = role!; account.Phone = phone; account.UpdatedAt = DateTimeOffset.UtcNow; account.Active = staff.Active = body.Active ?? account.Active;
        if (!string.IsNullOrWhiteSpace(body.Password)) account.PasswordHash = PasswordHashing.Hash(body.Password);
        var assignment = await db.StaffAssignments.SingleOrDefaultAsync(x => x.StaffId == account.Id && x.StoreId == staff.StoreId, ct); if (assignment is not null) { assignment.Role = role!; assignment.Active = account.Active; }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff account updated", Resource = $"Staff:{account.Id};Store:{staff.StoreId};Active:{account.Active};Role:{account.Role}" });
        await db.SaveChangesAsync(ct); return Results.Ok(new { staff.Id, staffId = account.Id, account.Name, account.Email, account.Role, account.StoreId, account.Active });
    }
    static async Task<IResult> DeactivateStaffAccount(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Allowed(user)) return Results.Forbid(); var staff = await db.StaffMembers.SingleOrDefaultAsync(x => x.Id == id, ct); if (staff is null) return Results.NotFound(); if (!CanManageStore(user, staff.StoreId)) return Results.Forbid(); var account = await db.IdentityAccounts.SingleOrDefaultAsync(x => x.Id == staff.UserId, ct); if (account is null) return Results.NotFound();
        account.Active = staff.Active = false; var assignments = await db.StaffAssignments.Where(x => x.StaffId == account.Id).ToListAsync(ct); foreach (var assignment in assignments) assignment.Active = false;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff account deactivated", Resource = $"Staff:{account.Id};Store:{staff.StoreId}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static readonly string[] StaffRoles = ["Picker", "Store Staff", "Supervisor"];
    static async Task<IResult> AssignStaff(StaffBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.StaffId) || string.IsNullOrWhiteSpace(body.Role) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct)) return Results.BadRequest(); var account = DevUsers.All.SingleOrDefault(x => x.Id == body.StaffId && x.Role is "Picker" or "Rider"); if (account is null) return Results.BadRequest(new { error = "Select a registered picker or rider account." }); var assignment = await db.StaffAssignments.SingleOrDefaultAsync(x => x.StaffId == body.StaffId && x.StoreId == body.StoreId, ct); if (assignment is null) { assignment = new StaffAssignment { StaffId = body.StaffId, StoreId = body.StoreId, Role = body.Role }; db.StaffAssignments.Add(assignment); } else { assignment.Role = body.Role; assignment.Active = true; } var staff = await db.StaffMembers.SingleOrDefaultAsync(x => x.UserId == body.StaffId && x.StoreId == body.StoreId, ct); if (staff is null) db.StaffMembers.Add(new StaffMember { UserId = account.Id, Name = account.Name, Email = account.Email, Role = body.Role, StoreId = body.StoreId }); else { staff.Role = body.Role; staff.Active = true; } db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store staff assigned", Resource = $"Staff:{body.StaffId};Store:{body.StoreId};Role:{body.Role}" }); await db.SaveChangesAsync(ct); return Results.Ok(assignment); }
    static async Task<IResult> RemoveStaff(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var assignment = await db.StaffAssignments.FindAsync([id], ct); if (assignment is null) return Results.NotFound(); assignment.Active = false; var staff = await db.StaffMembers.SingleOrDefaultAsync(x => x.UserId == assignment.StaffId && x.StoreId == assignment.StoreId, ct); if (staff is not null) staff.Active = false; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store staff unassigned", Resource = $"Staff:{assignment.StaffId};Store:{assignment.StoreId}" }); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    static async Task<IResult> UpdateShift(Guid id, ShiftBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); if (body.EndsAt <= body.StartsAt) return Results.BadRequest(new { error = "Shift end must be after its start." }); var shift = await db.StaffShifts.FindAsync([id], ct); if (shift is null) return Results.NotFound(); if (shift.Status != AttendanceStatus.Scheduled) return Results.Conflict(new { error = "Only scheduled shifts may be edited." }); shift.StartsAt = body.StartsAt; shift.EndsAt = body.EndsAt; shift.Role = body.Role; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff shift updated", Resource = $"Shift:{id};Store:{shift.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(shift); }
    static async Task<IResult> DeleteShift(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var shift = await db.StaffShifts.FindAsync([id], ct); if (shift is null) return Results.NotFound(); if (shift.Status != AttendanceStatus.Scheduled) return Results.Conflict(new { error = "Only scheduled shifts may be removed." }); db.StaffShifts.Remove(shift); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff shift removed", Resource = $"Shift:{id};Store:{shift.StoreId}" }); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    static async Task<IResult> Movements(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var q = db.StockMovements.AsQueryable(); if (!string.IsNullOrWhiteSpace(storeId)) q = q.Where(x => x.StoreId == storeId); return Results.Ok(await q.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct)); }
    static async Task<IResult> AdjustStock(Guid productId, StockAdjustmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Reason)) return Results.BadRequest(new { error = "A reason is required for stock adjustment." }); var stock = await db.StoreInventory.FindAsync([productId, body.StoreId], ct); if (stock is null) return Results.NotFound(); var delta = body.Available - stock.Available; if (body.Available < stock.Reserved) return Results.Conflict(new { error = "Available stock cannot be below reserved stock." }); if (delta == 0) return Results.Ok(stock); stock.Available = body.Available; stock.Version++; db.StockMovements.Add(new StockMovement { ProductId = productId, StoreId = body.StoreId, Type = "Adjustment", QuantityDelta = delta, Reason = body.Reason.Trim(), ActorId = Actor(user) }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Stock adjusted by {delta}: {body.Reason.Trim()}", Resource = $"Product:{productId};Store:{body.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(stock); }
    static async Task<IResult> CancelOrder(Guid id, CancelBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Reason)) return Results.BadRequest(new { error = "Cancellation reason is required." }); var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct); if (order is null) return Results.NotFound(); if (order.Status is not (OrderStatus.Placed or OrderStatus.Picking)) return Results.Conflict(new { error = "Store intake cancellation is only available before picking is complete." }); if (body.StoreId != order.StoreId) return Results.Forbid(); foreach (var line in order.Lines) { var stock = await db.StoreInventory.FindAsync([line.ProductId, order.StoreId!], ct); if (stock is not null) { stock.Available += line.Quantity; stock.Reserved = Math.Max(0, stock.Reserved - line.Quantity); stock.Version++; } } order.Status = OrderStatus.Cancelled; order.CancellationReason = body.Reason.Trim(); order.CancelledBy = Actor(user); order.CancelledAt = DateTimeOffset.UtcNow; order.Version++; db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = "Cancelled", ActorId = Actor(user), Note = body.Reason.Trim() }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Order cancelled by store manager", Resource = $"Order:{id};Store:{order.StoreId};Reason:{body.Reason.Trim()}" }); await db.SaveChangesAsync(ct); return Results.Ok(order); }
    static async Task<IResult> AcceptOrder(Guid id, AssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id, ct); if (order is null) return Results.NotFound(); if (order.StoreId != body.StoreId) return Results.Forbid(); if (order.Status != OrderStatus.Placed) return Results.Conflict(new { error = "Only incoming placed orders can be accepted." }); if (string.IsNullOrWhiteSpace(order.PickerId)) return Results.Conflict(new { error = "Assign an active store picker before accepting the order." }); order.Status = OrderStatus.Picking; order.Version++; db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = "Picking", ActorId = Actor(user), Note = "Store manager accepted incoming order." }); db.Outbox.Add(new OutboxMessage { EventType = "OrderAcceptedByStore", Payload = System.Text.Json.JsonSerializer.Serialize(new { orderId = id, storeId = order.StoreId, pickerId = order.PickerId }) }); db.Notifications.Add(new Notification { UserId = order.PickerId, Title = "Order accepted", Message = $"Order {id} was accepted by the store and is ready for picking.", Type = "OrderWorkflow" }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Incoming order accepted", Resource = $"Order:{id};Store:{order.StoreId};Picker:{order.PickerId}" }); await db.SaveChangesAsync(ct); return Results.Ok(order); }
    static async Task<IResult> EscalateSla(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound(); if (order.DeliveryDeadline is null || order.DeliveryDeadline >= DateTimeOffset.UtcNow || order.Status is OrderStatus.Delivered or OrderStatus.Cancelled) return Results.Conflict(new { error = "Only currently overdue active orders can be escalated." }); var title = $"Overdue order {id}"; if (!await db.Notifications.AnyAsync(x => x.Type == "OrderSla" && x.Title == title, ct)) db.Notifications.Add(new Notification { Title = title, Message = $"Order {id} is overdue for store {order.StoreId}; current status: {order.Status}.", Type = "OrderSla" }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "SLA escalation raised", Resource = $"Order:{id};Store:{order.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(new { order.Id, escalated = true }); }
    static async Task<IResult> AcknowledgeSla(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var title = $"Overdue order {id}"; var alert = await db.Notifications.SingleOrDefaultAsync(x => x.Type == "OrderSla" && x.Title == title, ct); if (alert is null) return Results.NotFound(); alert.Read = true; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "SLA escalation acknowledged", Resource = $"Order:{id}" }); await db.SaveChangesAsync(ct); return Results.Ok(alert); }
    static async Task<IResult> DispatchTransfer(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var x = await db.StockTransfers.FindAsync([id], ct); if (x is null) return Results.NotFound(); if (x.Status != "Requested") return Results.Conflict(new { error = "Only requested transfers can be dispatched." }); var stock = await db.StoreInventory.FindAsync([x.ProductId, x.FromStoreId], ct); if (stock is null || stock.Available < x.Quantity) return Results.Conflict(new { error = "Insufficient source branch stock." }); stock.Available -= x.Quantity; stock.Version++; x.Status = "Dispatched"; x.DispatchedBy = Actor(user); x.DispatchedAt = DateTimeOffset.UtcNow; db.StockMovements.Add(new StockMovement { ProductId = x.ProductId, StoreId = x.FromStoreId, Type = "Transfer dispatched", QuantityDelta = -x.Quantity, Reason = "Inter-store transfer", ActorId = Actor(user), Reference = id.ToString() }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stock transfer dispatched", Resource = $"Transfer:{id};From:{x.FromStoreId};To:{x.ToStoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    static async Task<IResult> ReceiveTransfer(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var x = await db.StockTransfers.FindAsync([id], ct); if (x is null) return Results.NotFound(); if (x.Status != "Dispatched") return Results.Conflict(new { error = "Transfer must be dispatched before receipt." }); var stock = await db.StoreInventory.FindAsync([x.ProductId, x.ToStoreId], ct); if (stock is null) { stock = new StoreInventoryItem { ProductId = x.ProductId, StoreId = x.ToStoreId }; db.StoreInventory.Add(stock); } stock.Available += x.Quantity; stock.Version++; x.Status = "Received"; x.ReceivedBy = Actor(user); x.ReceivedAt = DateTimeOffset.UtcNow; db.StockMovements.Add(new StockMovement { ProductId = x.ProductId, StoreId = x.ToStoreId, Type = "Transfer received", QuantityDelta = x.Quantity, Reason = "Inter-store transfer", ActorId = Actor(user), Reference = id.ToString() }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stock transfer received", Resource = $"Transfer:{id};From:{x.FromStoreId};To:{x.ToStoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    static async Task<IResult> RejectTransfer(Guid id, CancelBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!Allowed(user)) return Results.Forbid(); var x = await db.StockTransfers.FindAsync([id], ct); if (x is null) return Results.NotFound(); if (x.Status != "Requested") return Results.Conflict(new { error = "Only requested transfers may be rejected." }); x.Status = "Rejected"; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stock transfer rejected", Resource = $"Transfer:{id};Reason:{body.Reason}" }); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    public sealed record ReceiptLineBody(Guid ProductId, int Quantity);
    public sealed record ReceiptBody(Guid PurchaseOrderId, string StoreId, List<ReceiptLineBody>? Lines = null);
    public sealed record DamagedBody(Guid ProductId, string StoreId, int Quantity, string Note);
    public sealed record AvailabilityBody(string StoreId, bool Available);
    public sealed record AssignmentBody(string StoreId, string? PickerId, bool IsPriority, DateTimeOffset? DeliveryDeadline);
    public sealed record PackingReviewBody(bool Passed, string? Note);
    public sealed record BatchBody(Guid ProductId, string StoreId, int Quantity, int ReorderAt, DateOnly? ExpiryDate);
    public sealed record PriceBody(string StoreId, decimal Price, string Reason);
    public sealed record CapacityBody(string StoreId, int Capacity);
    public sealed record StaffBody(string StaffId, string Role, string StoreId);
    static string? NormalizeStaffPhone(string? input) { var digits = new string((input ?? string.Empty).Where(char.IsDigit).ToArray()); if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..]; return digits.Length == 10 ? digits : null; }
    public sealed record StaffAccountBody(string? Name, string? Email, string? Role, string? StoreId, string? Password, bool? Active = null, string? Phone = null);
    public sealed record ShiftBody(string Role, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
    public sealed record StockAdjustmentBody(string StoreId, int Available, string Reason);
    public sealed record CancelBody(string StoreId, string Reason);
    public sealed record RiderStoreBody(string? StoreId);
}

using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;
using Minto.Domain;
using Minto.Domain.Geography;
using Minto.Api.Identity;

namespace Minto.Api.Features;

/// <summary>Persisted operational features shared by customer, picker, rider and admin clients.</summary>
public static class FeatureEndpoints
{
    public static IEndpointRouteBuilder MapFeatureEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapStoreAllocationQrEndpoints();
        app.MapManagerOperationsEndpoints();
        app.MapCentralAdminEndpoints();
        var g = app.MapGroup("/api/v1/features").WithTags("Features").RequireAuthorization();
        g.AddEndpointFilter(new RolePermissionEndpointFilter());
        g.MapGet("/orders/{id:guid}/picking-checklist", Checklist);
        g.MapPost("/orders/{id:guid}/pick-items/{lineId:guid}", PickItem);
        g.MapPost("/orders/{id:guid}/out-of-stock", ReportOutOfStock);
        g.MapGet("/orders/{id:guid}/out-of-stock", ListOutOfStockForOrder);
        g.MapPost("/orders/{id:guid}/replacements", ProposeReplacement);
        g.MapGet("/orders/{id:guid}/replacements", ListReplacements);
        g.MapPost("/replacements/{id:guid}/review", ReviewReplacement);
        g.MapPost("/orders/{id:guid}/delivery-proof", DeliveryProof);
        g.MapPost("/orders/{id:guid}/location", RecordLocation);
        g.MapGet("/orders/{id:guid}/tracking", Tracking);
        g.MapPost("/riders/{id}/kyc", SubmitKyc);
        g.MapPost("/riders/{id}/kyc/review", ReviewKyc);
        g.MapPost("/riders/{id}/availability", Availability);
        g.MapPost("/riders/{id}/status", UpdateRiderStatus);
        g.MapGet("/riders", ListRiders);
        g.MapPut("/riders/{id}/assignment", AssignRider);
        g.MapGet("/riders/me/assignment", RiderAssignment);
        g.MapPost("/pickers/me/availability", PickerAvailability);
        g.MapGet("/inventory/alerts", InventoryAlerts);
        g.MapPost("/complaints", CreateComplaint);
        g.MapGet("/complaints", ListComplaints);
        g.MapPost("/complaints/{id:guid}/resolve", ResolveComplaint);
        g.MapPost("/complaints/{id:guid}/status", SetComplaintStatus);
        g.MapPost("/refunds", CreateRefund);
        g.MapPost("/refunds/{id:guid}/review", ReviewRefund);
        g.MapGet("/shifts", ListShifts); g.MapPost("/shifts", CreateShift); g.MapPost("/shifts/{id:guid}/attendance", Attendance);
        g.MapGet("/riders/me/finance", RiderFinance);
        g.MapGet("/riders/me/payout-account", RiderPayoutAccount);
        g.MapPost("/riders/me/payout-account/onboarding", StartRiderPayoutOnboarding);
        g.MapGet("/riders/me/payouts", RiderPayoutHistory);
        g.MapPost("/riders/me/payouts/{periodType}", RequestRiderPayout);
        g.MapPost("/riders/me/payouts/{id:guid}/retry", RetryRiderPayout);
        g.MapGet("/riders/me/ratings", RiderRatings);
        g.MapGet("/gigs", ListAdminGigs); g.MapPost("/gigs", CreateGig);
        g.MapGet("/riders/me/gigs", ListRiderGigs);
        g.MapPost("/riders/me/gigs/{slotId:guid}/book", BookRiderGig);
        g.MapPost("/riders/me/gigs/{slotId:guid}/cancel", CancelRiderGig);
        g.MapGet("/riders/me/offers", ListRiderOffers);
        g.MapPost("/riders/me/withdrawals", RequestWithdrawal);
        g.MapGet("/settlements", ListSettlements);
        g.MapPost("/settlements", CreateSettlement); g.MapPost("/settlements/{id:guid}/settle", Settle);
        g.MapGet("/reports", Reports);
        g.MapGet("/coupons", Coupons); g.MapPost("/coupons/validate", ValidateCoupon); g.MapPost("/coupons", CreateCoupon); g.MapGet("/coupons/history", CouponHistory);
        g.MapGet("/checkout/rules", CheckoutRules); g.MapPost("/checkout/rules", SaveCheckoutRules); g.MapGet("/wallet", CustomerWallet); g.MapPost("/wallet/topups", StartWalletTopup); g.MapGet("/referrals", Referrals); g.MapPost("/referrals/claim", ClaimReferral);
        g.MapGet("/loyalty", Loyalty); g.MapPost("/loyalty/redeem", RedeemPoints);
        g.MapPost("/push-subscriptions", SubscribePush);
        g.MapGet("/permissions", Permissions);
        g.MapPost("/orders/{id:guid}/quality-check", Quality);
        g.MapPost("/orders/{id:guid}/handover", HandoverOrder);
        g.MapPut("/orders/{id:guid}/packages", SavePackages);
        g.MapPut("/inventory/products/{productId:guid}/location", SaveProductLocation);
        g.MapGet("/picker/out-of-stock-reports", ListPickerOutOfStockReports);
        g.MapGet("/rider-issues", ListRiderIssues); g.MapPost("/rider-issues", RiderIssue); g.MapPost("/rider-issues/{id:guid}/resolve", ResolveRiderIssue);
        g.MapPost("/rider-ratings", RiderRating);
        g.MapGet("/riders/{id}/reminders", Reminders);
        g.MapPost("/addresses", AddAddress); g.MapGet("/addresses", Addresses); g.MapPut("/addresses/{id:guid}", UpdateAddress); g.MapDelete("/addresses/{id:guid}", RemoveAddress); g.MapGet("/wishlist", Wishlist); g.MapPost("/wishlist", AddWishlist); g.MapDelete("/wishlist/{productId:guid}", RemoveWishlist);
        g.MapPost("/reviews", ProductReview);
        g.MapPost("/subscriptions", Subscription); g.MapGet("/subscriptions", Subscriptions);
        g.MapPost("/support", Support); g.MapGet("/support", SupportList); g.MapPost("/support/{id:guid}/reply", SupportReply);
        g.MapPost("/payments", Payment);
        g.MapPost("/payments/stripe-checkout", CreateStripeCheckout);
        g.MapPost("/payments/stripe-complete", CompleteStripeCheckout);
        g.MapPost("/orders/{id:guid}/cancel", CancelOrder);
        g.MapPost("/preferences", Preferences); g.MapGet("/preferences", GetPreferences);
        g.MapGet("/stores", Stores); g.MapPost("/stores", CreateStore); g.MapPut("/stores/{id:guid}", UpdateStore);
        g.MapGet("/serviceability", Serviceability).AllowAnonymous();
        g.MapGet("/serviceability/address", ServiceabilityForAddress).AllowAnonymous();
        g.MapGet("/catalog/categories", ListProductCategories); g.MapPost("/catalog/categories", CreateProductCategory);
        g.MapGet("/catalog/products", ManagedProducts); g.MapPost("/catalog/products", CreateManagedProduct); g.MapPut("/catalog/products/{id:guid}", UpdateManagedProduct); g.MapDelete("/catalog/products/{id:guid}", DeleteManagedProduct); g.MapPut("/catalog/products/{id:guid}/stock", UpdateManagedStock);
        g.MapGet("/suppliers", ListSuppliers); g.MapPost("/suppliers", CreateSupplier); g.MapGet("/purchase-orders", ListPurchaseOrders); g.MapPost("/purchase-orders", CreatePurchaseOrder); g.MapGet("/stock-transfers", ListTransfers); g.MapPost("/stock-transfers", CreateTransfer);
        g.MapGet("/audit", Audit); g.MapGet("/login-history", LoginHistory);
        g.MapGet("/orders/{id:guid}/timeline", Timeline);
        g.MapPost("/orders/{id:guid}/assignment", AssignOrder);
        g.MapGet("/dashboard", Dashboard);
        g.MapGet("/notifications", Notifications); g.MapPost("/notifications/broadcast", Broadcast); g.MapPost("/notifications/{id:guid}/read", MarkRead);
        g.MapPost("/staff/assignments", AssignStaff); g.MapGet("/staff/assignments", StaffAssignments);
        g.MapPost("/staff/leave", RequestLeave); g.MapPost("/staff/leave/{id:guid}/review", ReviewLeave);
        g.MapGet("/performance/{staffId}", Performance);
        g.MapGet("/performance/{staffId}/incentives", PickerIncentives);
        g.MapPut("/performance/{staffId}/incentives", SavePickerIncentive);
        g.MapGet("/export/{kind}", Export);
        return app;
    }

    private static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
    private static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole("Admin");
    private static IResult AdminOnly(ClaimsPrincipal user) => Results.Forbid();

    private static async Task<IResult> Checklist(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid();
        var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (order is not null && user.IsInRole("Picker") && !await CanPickerAccessStore(order, db, user, ct)) return Results.Forbid();
        if (order is null) return Results.NotFound();
        var locations = await db.ProductStoreLocations.Where(x => x.StoreId == order.StoreId && order.Lines.Select(line => line.ProductId).Contains(x.ProductId)).ToDictionaryAsync(x => x.ProductId, ct);
        var productCodes = await db.Products.Where(product => order.Lines.Select(line => line.ProductId).Contains(product.Id)).ToDictionaryAsync(product => product.Id, product => product.SkuCode, ct);
        return Results.Ok(order.Lines.Select(x => new { x.Id, x.ProductId, x.ProductName, x.Quantity, Picked = x.PickedQuantity, Missing = x.MissingQuantity, Barcode = productCodes.GetValueOrDefault(x.ProductId) ?? x.ProductId.ToString("N"), SkuCode = productCodes.GetValueOrDefault(x.ProductId), Shelf = locations.GetValueOrDefault(x.ProductId)?.Shelf, Rack = locations.GetValueOrDefault(x.ProductId)?.Rack }));
    }
    private static async Task<IResult> PickItem(Guid id, Guid lineId, PickRequest request, MintoDbContext db, ClaimsPrincipal user, IWebHostEnvironment environment, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid();
        var line = await db.OrderLines.SingleOrDefaultAsync(x => x.Id == lineId && x.OrderId == id, ct);
        if (line is null) return Results.NotFound();
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return Results.NotFound();
        if (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct)) return Results.Forbid();
        if (order.Status != OrderStatus.Picking) return Results.Conflict(new { error = "Start picking before verifying items." });
        var barcode = request.Barcode.Trim();
        var localDemoBarcode = environment.IsDevelopment() && barcode == "123";
        var product = await db.Products.SingleOrDefaultAsync(x => x.Id == line.ProductId, ct);
        var matchesProductCode = string.Equals(barcode, line.ProductId.ToString("N"), StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(product?.SkuCode) && string.Equals(barcode, product.SkuCode, StringComparison.OrdinalIgnoreCase));
        if (!localDemoBarcode && !matchesProductCode) return Results.BadRequest(new { error = "Barcode does not match this product. Check the product SKU/barcode with your store manager." });
        var remaining = line.Quantity - line.PickedQuantity - line.MissingQuantity;
        if (request.Quantity < 1 || request.Quantity > remaining) return Results.BadRequest(new { error = $"Quantity must be between 1 and the remaining quantity ({remaining})." });
        line.PickedQuantity += request.Quantity; await db.SaveChangesAsync(ct); return Results.Ok(new { line.Id, line.ProductName, line.Quantity, Picked = line.PickedQuantity, Verified = true });
    }
    private static async Task<IResult> ReportOutOfStock(Guid id, OutOfStockBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker")) return Results.Forbid();
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return Results.NotFound();
        if (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct)) return Results.Forbid();
        var line = await db.OrderLines.SingleOrDefaultAsync(x => x.Id == body.OrderLineId && x.OrderId == id, ct);
        if (line is null) return Results.NotFound();
        if (order.Status != OrderStatus.Picking) return Results.Conflict(new { error = "Out-of-stock reports are only available while picking." });
        var remaining = line.Quantity - line.PickedQuantity;
        var alreadyReported = await db.PickerOutOfStockReports.Where(x => x.OrderLineId == line.Id && !x.Resolved).SumAsync(x => (int?)x.MissingQuantity, ct) ?? 0;
        if (body.MissingQuantity < 1 || body.MissingQuantity > remaining - alreadyReported) return Results.BadRequest(new { error = "Report a quantity within the unpicked, unreported amount." });
        var productStock = await db.Inventory.SingleOrDefaultAsync(x => x.ProductId == line.ProductId, ct);
        if (productStock is not null) { productStock.Reserved = Math.Max(0, productStock.Reserved - body.MissingQuantity); productStock.Version++; }
        var report = new PickerOutOfStockReport { OrderId = id, OrderLineId = line.Id, PickerId = Actor(user), StoreId = order.StoreId!, MissingQuantity = body.MissingQuantity, Note = body.Note?.Trim() };
        line.MissingQuantity += body.MissingQuantity;
        db.PickerOutOfStockReports.Add(report);
        db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = order.Status.ToString(), ActorId = Actor(user), Note = $"Out of stock: {line.ProductName} · {body.MissingQuantity}" });
        db.Notifications.Add(new Notification { Title = "Picker reported out of stock", Message = $"{line.ProductName} · {body.MissingQuantity} unavailable in store {order.StoreId} for order {order.Id}.", Type = "PickerOutOfStock" });
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/features/picker/out-of-stock-reports/{report.Id}", report);
    }
    private static async Task<IResult> SaveProductLocation(Guid productId, StoreLocationBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        if (user.IsInRole("Manager") && !ManagerStoreMatches(user, body.StoreId)) return Results.Forbid();
        if (!Guid.TryParse(body.StoreId, out var storeGuid) || string.IsNullOrWhiteSpace(body.Shelf) || string.IsNullOrWhiteSpace(body.Rack)) return Results.BadRequest(new { error = "Store, shelf, and rack are required." });
        if (!await db.Products.AnyAsync(x => x.Id == productId, ct) || !await db.Stores.AnyAsync(x => x.Id == storeGuid, ct)) return Results.NotFound();
        var location = await db.ProductStoreLocations.SingleOrDefaultAsync(x => x.ProductId == productId && x.StoreId == body.StoreId, ct);
        if (location is null) { location = new ProductStoreLocation { ProductId = productId, StoreId = body.StoreId, Shelf = body.Shelf.Trim(), Rack = body.Rack.Trim() }; db.ProductStoreLocations.Add(location); }
        else { location.Shelf = body.Shelf.Trim(); location.Rack = body.Rack.Trim(); location.UpdatedAt = DateTimeOffset.UtcNow; }
        await db.SaveChangesAsync(ct);
        return Results.Ok(location);
    }
    private static async Task<IResult> ListPickerOutOfStockReports(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        IsAdmin(user) || user.IsInRole("Manager")
            ? Results.Ok(await db.PickerOutOfStockReports.OrderByDescending(x => x.ReportedAt).Take(200).ToListAsync(ct))
            : Results.Forbid();
    private static async Task<IResult> ListOutOfStockForOrder(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return Results.NotFound();
        if (user.IsInRole("Picker") && (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct))) return Results.Forbid();
        if (!user.IsInRole("Picker") && !IsAdmin(user) && !user.IsInRole("Manager") && !(user.IsInRole("Customer") && order.CustomerId == Actor(user))) return Results.Forbid();
        return Results.Ok(await db.PickerOutOfStockReports.Where(x => x.OrderId == id).OrderBy(x => x.ReportedAt).ToListAsync(ct));
    }
    private static async Task<IResult> ProposeReplacement(Guid id, ReplacementRequestBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid();
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return Results.NotFound();
        if (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct)) return Results.Forbid();
        if (order.Status != OrderStatus.Picking || string.IsNullOrWhiteSpace(body.Reason)) return Results.BadRequest();
        var orderLine = await db.OrderLines.SingleOrDefaultAsync(x => x.Id == body.OrderLineId && x.OrderId == id, ct);
        if (orderLine is null || !await db.Products.AnyAsync(x => x.Id == body.ReplacementProductId && x.IsActive, ct)) return Results.NotFound();
        if (orderLine.ProductId == body.ReplacementProductId) return Results.BadRequest(new { error = "Choose a different product as the replacement." });
        if (orderLine.PickedQuantity > 0) return Results.Conflict(new { error = "Substitutions must be proposed before picking any units of this item." });
        if (!await db.Inventory.AnyAsync(x => x.ProductId == body.ReplacementProductId && x.Available >= orderLine.Quantity, ct)) return Results.Conflict(new { error = "The selected replacement does not have enough stock for this order." });
        if (!await db.Inventory.AnyAsync(x => x.ProductId == body.ReplacementProductId && x.Available > 0, ct)) return Results.Conflict(new { error = "The selected replacement is not currently available." });
        if (await db.Replacements.AnyAsync(x => x.OrderLineId == body.OrderLineId && x.Status == ReplacementStatus.Proposed, ct)) return Results.Conflict(new { error = "A replacement is already awaiting customer review." });
        var entity = new ReplacementRequest { OrderId = id, OrderLineId = body.OrderLineId, ReplacementProductId = body.ReplacementProductId, Reason = body.Reason.Trim() };
        db.Replacements.Add(entity);
        db.Notifications.Add(new Notification { UserId = order.CustomerId, Title = "Approve an order replacement", Message = $"Your picker suggested a replacement for order {order.Id}. Review it in your order details.", Type = "OrderReplacement" });
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/replacements/{entity.Id}", entity);
    }
    private static async Task<IResult> ListReplacements(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound();
        if (user.IsInRole("Customer") && order.CustomerId != Actor(user)) return Results.Forbid();
        if (user.IsInRole("Rider") && order.RiderId != Actor(user)) return Results.Forbid();
        if (user.IsInRole("Picker") && (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct))) return Results.Forbid();
        return Results.Ok(await db.Replacements.Where(x => x.OrderId == id).ToListAsync(ct));
    }
    private static async Task<IResult> ReviewReplacement(Guid id, ReviewBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.Replacements.FindAsync([id], ct); if (item is null) return Results.NotFound();
        if (!user.IsInRole("Customer") && !IsAdmin(user)) return Results.Forbid();
        if (user.IsInRole("Customer") && !await db.Orders.AnyAsync(x => x.Id == item.OrderId && x.CustomerId == Actor(user), ct)) return Results.Forbid();
        if (item.Status != ReplacementStatus.Proposed) return Results.Conflict(new { error = "This replacement request has already been reviewed." });
        if (body.Approved)
        {
            var order = await db.Orders.FindAsync([item.OrderId], ct);
            var line = await db.OrderLines.SingleOrDefaultAsync(x => x.Id == item.OrderLineId && x.OrderId == item.OrderId, ct);
            var replacement = await db.Products.SingleOrDefaultAsync(x => x.Id == item.ReplacementProductId && x.IsActive, ct);
            var replacementStock = await db.Inventory.SingleOrDefaultAsync(x => x.ProductId == item.ReplacementProductId, ct);
            if (order is null || line is null || replacement is null || replacementStock is null || replacementStock.Available < line.Quantity || order.Status != OrderStatus.Picking) return Results.Conflict(new { error = "The replacement is no longer available for this active pick." });
            var originalStock = await db.Inventory.SingleOrDefaultAsync(x => x.ProductId == line.ProductId, ct);
            if (originalStock is not null) { var stillReserved = Math.Max(0, line.Quantity - line.MissingQuantity); originalStock.Reserved = Math.Max(0, originalStock.Reserved - stillReserved); originalStock.Available += stillReserved; originalStock.Version++; }
            replacementStock.Available -= line.Quantity; replacementStock.Reserved += line.Quantity; replacementStock.Version++;
            line.ProductId = replacement.Id; line.ProductName = replacement.Name; line.MissingQuantity = 0;
            foreach (var report in await db.PickerOutOfStockReports.Where(x => x.OrderLineId == line.Id && !x.Resolved).ToListAsync(ct)) report.Resolved = true;
            db.OrderEvents.Add(new OrderEvent { OrderId = order.Id, Status = order.Status.ToString(), ActorId = Actor(user), Note = $"Customer approved replacement: {replacement.Name}" });
        }
        item.Status = body.Approved ? ReplacementStatus.Approved : ReplacementStatus.Rejected; item.ReviewedBy = Actor(user); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    private static async Task<IResult> DeliveryProof(Guid id, ProofBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider") && !IsAdmin(user)) return Results.Forbid();
        var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound();
        if (user.IsInRole("Rider") && order.RiderId != Actor(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.Otp)) return Results.BadRequest(new { error = "Ask the customer for the delivery OTP." });
        if (!string.Equals(order.DeliveryOtp, body.Otp, StringComparison.Ordinal)) return Results.BadRequest(new { error = "Delivery OTP verification failed." });
        var proof = new Domain.DeliveryProof { OrderId = id, SubmittedBy = Actor(user), PhotoData = body.PhotoData, CustomerOtp = body.Otp };
        db.DeliveryProofs.Add(proof); await db.SaveChangesAsync(ct); return Results.Ok(proof);
    }
    private static async Task<IResult> RecordLocation(Guid id, LocationBody body, MintoDbContext db, ClaimsPrincipal user, IHubContext<TrackingHub> hub, CancellationToken ct)
    {
        if (!user.IsInRole("Rider") && !IsAdmin(user)) return Results.Forbid();
        var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Rider") && order.RiderId != Actor(user)) return Results.Forbid();
        var location = new OrderLocation { OrderId = id, RiderId = Actor(user), Latitude = body.Latitude, Longitude = body.Longitude };
        db.OrderLocations.Add(location); await db.SaveChangesAsync(ct); await hub.Clients.Group(id.ToString()).SendAsync("order.location", location, ct); return Results.Ok(location);
    }
    private static async Task<IResult> Tracking(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Customer") && order.CustomerId != Actor(user)) return Results.Forbid(); if (user.IsInRole("Rider") && order.RiderId != Actor(user)) return Results.Forbid(); var rider = order.RiderId is null ? null : await db.Riders.Where(item => item.Id == order.RiderId).Select(item => new { item.Name, item.Vehicle }).FirstOrDefaultAsync(ct); return Results.Ok(new { Order = new { order.Id, order.Status, order.RiderId }, Rider = rider, Location = await db.OrderLocations.Where(x => x.OrderId == id).OrderByDescending(x => x.RecordedAt).FirstOrDefaultAsync(ct), Proof = await db.DeliveryProofs.Where(x => x.OrderId == id).OrderByDescending(x => x.SubmittedAt).FirstOrDefaultAsync(ct) }); }
    private static async Task<IResult> SubmitKyc(string id, KycBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (Actor(user) != id && !IsAdmin(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.Type) || string.IsNullOrWhiteSpace(body.DocumentReference)) return Results.BadRequest(new { error = "KYC type and document reference are required." });
        var rider = await db.Riders.FindAsync([id], ct) ?? new RiderProfile { Id = id, Name = body.Name?.Trim() is { Length: > 0 } name ? name : id };
        if (!string.IsNullOrWhiteSpace(body.Name)) rider.Name = body.Name.Trim();
        if (!string.IsNullOrWhiteSpace(body.Vehicle)) rider.Vehicle = body.Vehicle.Trim();
        rider.KycStatus = ReviewStatus.Pending;
        db.Riders.Update(rider); var document = new KycDocument { RiderId = id, Type = body.Type.Trim(), DocumentReference = body.DocumentReference }; db.KycDocuments.Add(document); await db.SaveChangesAsync(ct); return Results.Ok(new { document.Id, document.RiderId, document.Type, document.Status, document.SubmittedAt });
    }
    private static async Task<IResult> Availability(string id, AvailabilityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (Actor(user) != id && !IsAdmin(user)) return Results.Forbid();
        var rider = await db.Riders.FindAsync([id], ct) ?? new RiderProfile { Id = id, Name = id };
        if (rider.IsSuspended && body.Online) return Results.BadRequest(new { error = "Rider access is suspended." });
        if (body.Online && rider.KycStatus != ReviewStatus.Approved) return Results.Conflict(new { error = "KYC approval is required before going online." });
        if (body.Online && (rider.ZoneId is null || string.IsNullOrWhiteSpace(rider.StoreId))) return Results.Conflict(new { error = "Operations must assign your store and service zone before you can go online." });
        rider.IsOnline = body.Online; db.Riders.Update(rider);
        if (!body.Online)
        {
            var shifts = await db.StaffShifts.Where(x => x.StaffId == id && x.Role == "Rider" && x.Status == AttendanceStatus.CheckedIn).ToListAsync(ct);
            foreach (var shift in shifts) { shift.Status = AttendanceStatus.CheckedOut; shift.EndsAt = DateTimeOffset.UtcNow; }
        }
        await db.SaveChangesAsync(ct); return Results.Ok(rider);
    }
    private static async Task<IResult> ListRiders(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        return Results.Ok(await db.Riders.OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Phone, x.Vehicle, Kyc = x.KycStatus.ToString(), Status = x.IsSuspended ? "Blocked" : x.IsOnline ? "Online" : "Offline", ApplicationStatus = db.RiderApplications.Where(application => application.RiderId == x.Id).Select(application => application.Status).FirstOrDefault() ?? "Not started" }).ToListAsync(ct));
    }
    private static async Task<IResult> UpdateRiderStatus(string id, StatusBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user)) return Results.Forbid();
        var rider = await db.Riders.FindAsync([id], ct) ?? new RiderProfile { Id = id, Name = id };
        rider.IsSuspended = body.Suspended; if (body.Suspended) rider.IsOnline = false; db.Riders.Update(rider); await db.SaveChangesAsync(ct); return Results.Ok(rider);
    }
    private static async Task<IResult> AssignRider(string id, RiderAssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user)) return Results.Forbid();
        if (!Guid.TryParse(body.ZoneId, out var zoneId)) return Results.BadRequest(new { error = "Choose an active service zone." });
        var zone = await db.ServiceZones.SingleOrDefaultAsync(x => x.Id == zoneId && x.IsActive, ct);
        if (zone is null || !Guid.TryParse(zone.StoreId, out var storeId) || !await db.Stores.AnyAsync(x => x.Id == storeId, ct)) return Results.BadRequest(new { error = "The service zone has no active store assignment." });
        var rider = await db.Riders.FindAsync([id], ct); if (rider is null) return Results.NotFound();
        rider.ZoneId = zone.Id; rider.StoreId = zone.StoreId; await db.SaveChangesAsync(ct);
        return Results.Ok(new { rider.Id, rider.StoreId, rider.ZoneId, zone.Name, store = await db.Stores.Where(x => x.Id == storeId).Select(x => x.Name).SingleAsync(ct) });
    }
    private static async Task<IResult> RiderAssignment(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var rider = await db.Riders.FindAsync([Actor(user)], ct); if (rider is null) return Results.NotFound();
        var zone = rider.ZoneId is null ? null : await db.ServiceZones.Where(x => x.Id == rider.ZoneId).Select(x => new { x.Id, x.Name }).SingleOrDefaultAsync(ct);
        var store = Guid.TryParse(rider.StoreId, out var storeId) ? await db.Stores.Where(x => x.Id == storeId).Select(x => new { id = x.Id.ToString(), x.Name, x.Address }).SingleOrDefaultAsync(ct) : null;
        var checkIn = await db.StaffShifts.Where(x => x.StaffId == rider.Id && x.Role == "Rider" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
        return Results.Ok(new { zone, store, checkedIn = checkIn is not null, checkedInAt = checkIn?.StartsAt });
    }
    private static async Task<IResult> PickerAvailability(PickerShiftBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid();
        var staffId = Actor(user); var now = DateTimeOffset.UtcNow;
        if (body.Online && (string.IsNullOrWhiteSpace(body.StoreId) || !Guid.TryParse(body.StoreId, out var storeGuid) || !await db.Stores.AnyAsync(x => x.Id == storeGuid, ct))) return Results.BadRequest(new { error = "Choose a valid store before checking in." });
        var active = await db.StaffShifts.Where(x => x.StaffId == staffId && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
        if (body.Online)
        {
            if (active is not null) return Results.Ok(active);
            var shift = new StaffShift { StaffId = staffId, Role = "Picker", StoreId = body.StoreId, StartsAt = now, EndsAt = now.AddHours(12), Status = AttendanceStatus.CheckedIn };
            db.StaffShifts.Add(shift); await db.SaveChangesAsync(ct); return Results.Ok(shift);
        }
        if (active is null) return Results.Ok(new { online = false });
        active.EndsAt = now; active.Status = AttendanceStatus.CheckedOut; await db.SaveChangesAsync(ct); return Results.Ok(active);
    }
    private static async Task<IResult> ReviewKyc(string id, ReviewBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && (!user.IsInRole("Manager") || !body.Approved)) return Results.Forbid();
        var application = await db.RiderApplications.FindAsync([id], ct);
        if (application is null || application.Status != "Submitted") return Results.Conflict(new { error = "The rider application must be completed and submitted before it can be reviewed." });
        var rider = await db.Riders.FindAsync([id], ct) ?? new RiderProfile { Id = id, Name = id };
        rider.KycStatus = body.Approved ? ReviewStatus.Approved : ReviewStatus.Rejected; rider.KycReviewedBy = Actor(user); rider.KycReviewedAt = DateTimeOffset.UtcNow;
        foreach (var document in await db.KycDocuments.Where(item => item.RiderId == id).ToListAsync(ct)) document.Status = rider.KycStatus;
        if (application is not null) { application.Status = body.Approved ? "Approved" : "Rejected"; application.UpdatedAt = DateTimeOffset.UtcNow; }
        db.Riders.Update(rider); await db.SaveChangesAsync(ct); return Results.Ok(rider);
    }
    private static async Task<IResult> InventoryAlerts(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        var low = await db.Inventory.Join(db.Products, i => i.ProductId, p => p.Id, (i, p) => new { p.Id, p.Name, i.Available }).Where(x => x.Available <= 5).ToListAsync(ct);
        var expiring = await db.InventoryBatches.Where(x => x.ExpiryDate != null && x.ExpiryDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7))).ToListAsync(ct); return Results.Ok(new { lowStock = low, expiring });
    }
    private static async Task<IResult> CreateComplaint(ComplaintBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var order = await db.Orders.FindAsync([body.OrderId], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Customer") && order.CustomerId != Actor(user)) return Results.Forbid(); if (!user.IsInRole("Customer") && !IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var c = new Complaint { OrderId = body.OrderId, CustomerId = user.IsInRole("Customer") ? Actor(user) : order.CustomerId, Type = body.Type, Description = body.Description }; db.Complaints.Add(c); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/complaints/{c.Id}", c); }
    private static async Task<IResult> ListComplaints(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.Complaints.OrderByDescending(x => x.CreatedAt).ToListAsync(ct)) : Results.Ok(await db.Complaints.Where(x => x.CustomerId == Actor(user)).ToListAsync(ct));
    private static async Task<IResult> ResolveComplaint(Guid id, ReviewBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var c = await db.Complaints.FindAsync([id], ct); if (c is null) return Results.NotFound(); c.Status = body.Approved ? ComplaintStatus.Resolved : ComplaintStatus.Rejected; c.ResolvedBy = Actor(user); await db.SaveChangesAsync(ct); return Results.Ok(c); }
    private static async Task<IResult> SetComplaintStatus(Guid id, ComplaintStatusBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        if (!Enum.TryParse<ComplaintStatus>(body.Status, true, out var status) || status is not (ComplaintStatus.InProgress or ComplaintStatus.Resolved or ComplaintStatus.Rejected)) return Results.BadRequest(new { error = "Choose InProgress, Resolved, or Rejected." });
        var complaint = await db.Complaints.FindAsync([id], ct); if (complaint is null) return Results.NotFound();
        complaint.Status = status; complaint.ResolvedBy = status == ComplaintStatus.InProgress ? null : Actor(user);
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Complaint status changed to {status}", Resource = $"Complaint:{id};Order:{complaint.OrderId}" });
        await db.SaveChangesAsync(ct); return Results.Ok(complaint);
    }
    private static async Task<IResult> CreateRefund(RefundBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (body.Amount <= 0) return Results.BadRequest(new { error = "Refund amount must be positive." }); var order = await db.Orders.FindAsync([body.OrderId], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Customer") && order.CustomerId != Actor(user)) return Results.Forbid(); if (!user.IsInRole("Customer") && !IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var alreadyReserved = await db.Refunds.Where(x => x.OrderId == body.OrderId && x.Status != ReviewStatus.Rejected).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m; if (body.Amount > order.Total - alreadyReserved) return Results.BadRequest(new { error = "Requested refunds exceed the remaining refundable order amount." }); var r = new Refund { OrderId = body.OrderId, ComplaintId = body.ComplaintId, CustomerId = user.IsInRole("Customer") ? Actor(user) : order.CustomerId, Amount = body.Amount }; db.Refunds.Add(r); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/refunds/{r.Id}", r); }
    private static async Task<IResult> ListRefunds(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.Refunds.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> ReviewRefund(Guid id, ReviewBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        var refund = await db.Refunds.FindAsync([id], ct); if (refund is null) return Results.NotFound();
        if (!body.Approved) { if (refund.ProviderAttemptId is not null || refund.ProviderRefundId is not null) return Results.Conflict(new { error = "A refund request already reached Stripe. Resolve its provider status before changing the review decision." }); refund.Status = ReviewStatus.Rejected; refund.ReviewedBy = Actor(user); await db.SaveChangesAsync(ct); return Results.Ok(refund); }
        if (refund.ProviderRefundId is not null && refund.ProviderStatus is not ("failed" or "canceled")) return Results.Ok(refund);
        if (refund.ProviderRefundId is not null) { refund.ProviderRefundId = null; refund.ProviderAttemptId = Guid.NewGuid(); refund.ProviderStatus = null; refund.Status = ReviewStatus.Pending; await db.SaveChangesAsync(ct); }
        var payment = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == refund.OrderId, ct);
        var order = await db.Orders.FindAsync([refund.OrderId], ct);
        if (payment is null || string.IsNullOrWhiteSpace(payment.Reference) || payment.Status != "Succeeded" || order?.PaymentCompleted != true) return Results.Conflict(new { error = "No successful Stripe payment reference is linked to this order. Verify the successful payment before approving its refund." });
        var intentId = payment.Reference;
        try
        {
            if (intentId.StartsWith("cs_", StringComparison.Ordinal)) intentId = await stripe.GetCheckoutPaymentIntentAsync(intentId, ct) ?? string.Empty;
            if (!intentId.StartsWith("pi_", StringComparison.Ordinal)) return Results.Conflict(new { error = "The linked payment is not a Stripe PaymentIntent." });
            if (refund.ProviderAttemptId is null) { refund.ProviderAttemptId = Guid.NewGuid(); await db.SaveChangesAsync(ct); }
            var result = await stripe.RefundAsync(refund, intentId, ct);
            await db.Entry(refund).ReloadAsync(ct); refund.ProviderRefundId = result.Id; refund.ProviderStatus ??= result.Status;
            if (refund.ProviderStatus is not ("succeeded" or "pending")) { await db.SaveChangesAsync(ct); return Results.Conflict(new { error = $"Stripe returned refund status '{refund.ProviderStatus}'. Review the Stripe dashboard before retrying." }); }
            refund.Status = ReviewStatus.Approved; refund.ReviewedBy = Actor(user);
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stripe refund executed", Resource = $"Refund:{id};StripeRefund:{result.Id};Status:{result.Status}" }); await db.SaveChangesAsync(ct); return Results.Ok(refund);
        }
        catch (InvalidOperationException exception) { return Results.Problem(exception.Message, statusCode: 503); }
        catch (StripeRequestException exception) { return Results.Problem("Stripe did not accept this refund request. The refund remains pending review.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. Retry the same refund; Stripe idempotency prevents duplicate execution.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. Retry the same refund; Stripe idempotency prevents duplicate execution.", statusCode: 504); }
    }
    private static async Task<IResult> CreateStripeCheckout(StripeCheckoutBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == body.OrderId, ct); if (order is null) return Results.NotFound();
        if (order.CustomerId != Actor(user)) return Results.Forbid();
        if (!order.PaymentMethod.Equals("Stripe", StringComparison.OrdinalIgnoreCase) || order.PaymentCompleted) return Results.Conflict(new { error = "This order is not awaiting a Stripe payment." });
        var payment = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == order.Id, ct);
        if (payment?.Status == "Succeeded") return Results.Conflict(new { error = "This order is already paid." });
        if (payment is null) { payment = new PaymentRecord { OrderId = order.Id, CustomerId = order.CustomerId, Method = "Stripe", Amount = order.Total, Status = "CheckoutPending" }; db.Payments.Add(payment); await db.SaveChangesAsync(ct); }
        try
        {
            if (payment.Reference?.StartsWith("cs_", StringComparison.Ordinal) == true)
            {
                var existingUrl = await stripe.GetCheckoutSessionUrlAsync(payment.Reference, ct);
                if (existingUrl is not null) return Results.Ok(new { checkoutSessionId = payment.Reference, url = existingUrl });
            }
            var checkout = await stripe.CreateCheckoutSessionAsync(order, $"minto-checkout-{payment.Id:N}", ct);
            return Results.Ok(new { checkoutSessionId = checkout.Id, url = checkout.Url });
        }
        catch (InvalidOperationException exception) { return Results.Problem(exception.Message, statusCode: 503); }
        catch (StripeRequestException exception) { return Results.Problem("Stripe could not start checkout. The order remains unpaid.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. Retry this same order; the request is idempotent.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. Retry this same order; the request is idempotent.", statusCode: 504); }
    }
    private static async Task<IResult> CompleteStripeCheckout(StripeCompleteBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == body.OrderId, ct); if (order is null) return Results.NotFound(); if (order.CustomerId != Actor(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.CheckoutSessionId) || !body.CheckoutSessionId.StartsWith("cs_", StringComparison.Ordinal)) return Results.BadRequest(new { error = "Stripe checkout session ID is invalid." });
        try
        {
            if (!await stripe.VerifyPaidCheckoutSessionAsync(body.CheckoutSessionId, order.Id, order.Total, ct)) return Results.Conflict(new { error = "Stripe has not confirmed a paid INR checkout for this order." });
            var intentId = await stripe.GetCheckoutPaymentIntentAsync(body.CheckoutSessionId, ct); if (string.IsNullOrWhiteSpace(intentId)) return Results.Conflict(new { error = "Stripe checkout has no PaymentIntent." });
            var payment = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == order.Id, ct);
            if (payment is not null && payment.Reference is not null && payment.Reference != body.CheckoutSessionId && payment.Reference != intentId) return Results.Conflict(new { error = "A different payment is already linked to this order." });
            if (payment is null) { payment = new PaymentRecord { OrderId = order.Id, CustomerId = order.CustomerId, Method = "Stripe", Amount = order.Total }; db.Payments.Add(payment); }
            payment.Method = "Stripe"; payment.Reference = intentId; payment.Status = "Succeeded"; order.PaymentCompleted = true;
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stripe checkout payment verified", Resource = $"Order:{order.Id};PaymentIntent:{intentId}" }); await db.SaveChangesAsync(ct);
            return Results.Ok(new { orderId = order.Id, paymentStatus = payment.Status, paymentIntentId = intentId });
        }
        catch (StripeRequestException exception) { return Results.Problem("Stripe could not verify this checkout session.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. Retry verification.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. Retry verification.", statusCode: 504); }
    }
    private static async Task<IResult> CreateShift(ShiftBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var selfBooking = user.IsInRole("Picker") && body.Role.Equals("Picker", StringComparison.OrdinalIgnoreCase) && body.StaffId == Actor(user); if (!IsAdmin(user) && !user.IsInRole("Manager") && !selfBooking) return Results.Forbid(); if (body.EndsAt <= body.StartsAt) return Results.BadRequest(new { error = "Shift end must be after its start." }); if (!await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct)) return Results.BadRequest(new { error = "Select a valid store." }); if (!selfBooking && !await db.StaffAssignments.AnyAsync(x => x.StaffId == body.StaffId && x.StoreId == body.StoreId && x.Active, ct)) return Results.BadRequest(new { error = "Assign this staff member to the store before scheduling a shift." }); var overlapping = await db.StaffShifts.AnyAsync(x => x.StaffId == body.StaffId && x.Status != AttendanceStatus.Absent && body.StartsAt < x.EndsAt && body.EndsAt > x.StartsAt, ct); if (overlapping) return Results.Conflict(new { error = "This staff member already has an overlapping shift." }); var s = new StaffShift { StaffId = body.StaffId, Role = body.Role, StoreId = body.StoreId, StartsAt = body.StartsAt, EndsAt = body.EndsAt }; db.StaffShifts.Add(s); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff shift scheduled", Resource = $"Shift:{s.Id};Staff:{s.StaffId};Store:{s.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/shifts/{s.Id}", s); }
    private static async Task<IResult> ListShifts(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.StaffShifts.Where(x => storeId == null || x.StoreId == storeId).OrderByDescending(x => x.StartsAt).ToListAsync(ct)) : Results.Ok(await db.StaffShifts.Where(x => x.StaffId == Actor(user)).OrderByDescending(x => x.StartsAt).ToListAsync(ct));
    private static async Task<IResult> Attendance(Guid id, AttendanceBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var s = await db.StaffShifts.FindAsync([id], ct); if (s is null) return Results.NotFound(); var manager = IsAdmin(user) || user.IsInRole("Manager"); if (s.StaffId != Actor(user) && !manager) return Results.Forbid(); if (body.Status == AttendanceStatus.CheckedIn && s.Status != AttendanceStatus.Scheduled || body.Status == AttendanceStatus.CheckedOut && s.Status != AttendanceStatus.CheckedIn || body.Status == AttendanceStatus.Absent && (!manager || s.Status != AttendanceStatus.Scheduled)) return Results.Conflict(new { error = "Attendance can only move from scheduled to check-in, check-in to check-out, or scheduled to absent by a manager." }); s.Status = body.Status; if (body.Status == AttendanceStatus.CheckedIn && s.StartsAt > DateTimeOffset.UtcNow) s.StartsAt = DateTimeOffset.UtcNow; if (body.Status == AttendanceStatus.CheckedOut) s.EndsAt = DateTimeOffset.UtcNow; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Shift attendance recorded: {body.Status}", Resource = $"Shift:{id};Staff:{s.StaffId};Store:{s.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Ok(s); }
    private static async Task<IResult> ListAdminGigs(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user)) return Results.Forbid();
        return Results.Ok(await db.RiderGigSlots.OrderByDescending(x => x.StartsAt).ToListAsync(ct));
    }
    private static async Task<IResult> CreateGig(GigBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.Title) || string.IsNullOrWhiteSpace(body.Area)) return Results.BadRequest(new { error = "Gig title and area are required." });
        if (body.StartsAt >= body.EndsAt) return Results.BadRequest(new { error = "Gig end time must be after its start time." });
        if (body.MinimumHourlyPay < 0 || body.MaximumHourlyPay < body.MinimumHourlyPay) return Results.BadRequest(new { error = "Enter a valid hourly pay range." });
        if (body.Incentive < 0 || body.ExtraCharge < 0) return Results.BadRequest(new { error = "Optional amounts cannot be negative." });
        var gig = new RiderGigSlot { Title = body.Title.Trim(), Area = body.Area.Trim(), StartsAt = body.StartsAt, EndsAt = body.EndsAt, MinimumHourlyPay = body.MinimumHourlyPay, MaximumHourlyPay = body.MaximumHourlyPay, Incentive = body.Incentive, ExtraCharge = body.ExtraCharge, Note = string.IsNullOrWhiteSpace(body.Note) ? null : body.Note.Trim() };
        db.RiderGigSlots.Add(gig); await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/features/gigs/{gig.Id}", gig);
    }
    private static async Task<IResult> ListRiderGigs(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user); var now = DateTimeOffset.UtcNow;
        var slots = await db.RiderGigSlots.Where(x => x.IsLive && x.EndsAt > now).OrderBy(x => x.StartsAt).ToListAsync(ct);
        var bookings = await db.RiderGigBookings.Where(x => x.RiderId == riderId).ToListAsync(ct);
        return Results.Ok(new { slots, bookings });
    }
    private static async Task<IResult> BookRiderGig(Guid slotId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user); var now = DateTimeOffset.UtcNow;
        var slot = await db.RiderGigSlots.SingleOrDefaultAsync(x => x.Id == slotId && x.IsLive && x.EndsAt > now, ct);
        if (slot is null) return Results.NotFound();
        if (await db.RiderGigBookings.AnyAsync(x => x.RiderId == riderId && x.GigSlotId == slotId && x.Status == "Booked", ct)) return Results.Conflict(new { error = "You have already booked this gig." });
        if (await db.RiderGigBookings.AnyAsync(x => x.RiderId == riderId && x.Status == "Booked" && db.RiderGigSlots.Any(s => s.Id == x.GigSlotId && s.StartsAt < slot.EndsAt && s.EndsAt > slot.StartsAt), ct)) return Results.Conflict(new { error = "This gig overlaps another booked shift." });
        var booking = new RiderGigBooking { RiderId = riderId, GigSlotId = slotId }; db.RiderGigBookings.Add(booking); await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/features/riders/me/gigs/{booking.Id}", new { booking.Id, booking.RiderId, booking.GigSlotId, booking.BookedAt, booking.Status, slot });
    }
    private static async Task<IResult> CancelRiderGig(Guid slotId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var booking = await db.RiderGigBookings.SingleOrDefaultAsync(x => x.GigSlotId == slotId && x.RiderId == Actor(user) && x.Status == "Booked", ct);
        if (booking is null) return Results.NotFound(); booking.Status = "Cancelled"; await db.SaveChangesAsync(ct); return Results.Ok(booking);
    }
    private static async Task<IResult> ListRiderOffers(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        return Results.Ok(await db.RiderOffers.Where(x => x.IsLive && x.EndsAt > DateTimeOffset.UtcNow).OrderBy(x => x.StartsAt).ToListAsync(ct));
    }
    private static async Task<IResult> RiderFinance(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider") && !IsAdmin(user)) return Results.Forbid();
        var riderId = Actor(user);
        var payoutAccount = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == "Rider" && x.PayeeId == riderId, ct);
        var settlements = await db.CashSettlements.Where(x => x.RiderId == riderId).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.RiderId, x.StoreId, x.ExpectedAmount, x.CollectedAmount, x.SettledAmount, x.CreatedAt, x.SettledAt, x.SettledBy }).ToListAsync(ct);
        var deliveredOrders = await db.Orders.Where(x => x.RiderId == riderId && x.Status == OrderStatus.Delivered).OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.Total, x.RiderPay, x.PaymentMethod, x.CreatedAt }).ToListAsync(ct);
        var deliveryEvents = await db.OrderEvents.Where(x => x.ActorId == riderId && x.Status == nameof(OrderStatus.Delivered)).ToListAsync(ct);
        var delivered = deliveredOrders.Select(x => new { x.Id, x.Total, x.RiderPay, x.PaymentMethod, x.CreatedAt, DeliveredAt = deliveryEvents.Where(e => e.OrderId == x.Id).Select(e => (DateTimeOffset?)e.OccurredAt).FirstOrDefault() ?? x.CreatedAt }).ToList();
        var performance = await db.PerformanceSnapshots.Where(x => x.StaffId == riderId && x.Role == "Rider").OrderByDescending(x => x.Period).Take(100).ToListAsync(ct);
        var completedCash = settlements.Where(x => x.SettledAt is not null).Sum(x => x.SettledAmount);
        var codCollected = delivered.Where(x => x.PaymentMethod == "COD").Sum(x => x.Total);
        var submittedCash = settlements.Sum(x => x.CollectedAmount);
        var outstanding = Math.Max(0, codCollected - submittedCash);
        var mondayOffset = ((int)DateTime.UtcNow.DayOfWeek + 6) % 7;
        var weekStartDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-mondayOffset));
        var weeklyEarnings = performance.Where(x => x.Period >= weekStartDate).Sum(x => x.Earnings);
        var weeksAgo = new DateTimeOffset(weekStartDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).AddDays(-42);
        var weeks = Enumerable.Range(0, 7).Select(offset =>
        {
            var start = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-mondayOffset - (offset * 7)));
            return new { start = start.ToString("yyyy-MM-dd"), end = start.AddDays(7).ToString("yyyy-MM-dd") };
        }).ToArray();
        var stores = await db.Stores.Where(x => x.IsOpen).Select(x => new { id = x.Id.ToString(), x.Name, x.Address }).ToListAsync(ct);
        return Results.Ok(new { settlements, delivered, performance, stores, weeks, cashInHand = outstanding, cashLimit = 500m + Math.Max(0, weeklyEarnings), availableCashLimit = Math.Max(0, 500m + Math.Max(0, weeklyEarnings) - outstanding), settledCash = completedCash, walletProviderConnected = false, payoutsAvailable = payoutAccount?.PayoutsEnabled ?? false, tipsProviderConnected = false, withdrawableAmount = 0m, deductions = Array.Empty<object>(), tips = Array.Empty<object>(), financeProviderSetupRequired = payoutAccount is null || !payoutAccount.DetailsSubmitted || !payoutAccount.PayoutsEnabled, windowStart = weeksAgo });
    }

    private static async Task<IResult> RiderPayoutAccount(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user); var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == "Rider" && x.PayeeId == riderId, ct);
        return Results.Ok(new { connected = account is not null, stripeAccountId = account?.StripeAccountId, detailsSubmitted = account?.DetailsSubmitted ?? false, payoutsEnabled = account?.PayoutsEnabled ?? false, updatedAt = account?.UpdatedAt });
    }

    private static async Task<IResult> StartRiderPayoutOnboarding(RiderPayoutOnboardingBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user); var rider = await db.Riders.FindAsync([riderId], ct); if (rider is null) return Results.NotFound();
        if (rider.KycStatus != ReviewStatus.Approved) return Results.Conflict(new { error = "KYC approval is required before setting up payout details." });
        var application = await db.RiderApplications.FindAsync([riderId], ct);
        var email = string.IsNullOrWhiteSpace(body.Email) ? application?.Email : body.Email.Trim();
        if (!System.Net.Mail.MailAddress.TryCreate(email, out _)) return Results.BadRequest(new { error = "Enter a valid email for your Stripe payout account." });
        if (application is not null && !string.IsNullOrWhiteSpace(body.Email)) { application.Email = email; application.UpdatedAt = DateTimeOffset.UtcNow; }
        var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == "Rider" && x.PayeeId == riderId, ct);
        try
        {
            var link = await stripe.CreateConnectedAccountOnboardingLinkAsync(email!, application?.FullName ?? rider.Name, "Rider", riderId, account?.StripeAccountId, ct);
            if (account is null) { account = new StripeConnectedAccount { PayeeType = "Rider", PayeeId = riderId, StripeAccountId = link.AccountId, DetailsSubmitted = link.DetailsSubmitted, PayoutsEnabled = link.PayoutsEnabled }; db.StripeConnectedAccounts.Add(account); }
            else { account.DetailsSubmitted = link.DetailsSubmitted; account.PayoutsEnabled = link.PayoutsEnabled; account.UpdatedAt = DateTimeOffset.UtcNow; }
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { account.StripeAccountId, account.DetailsSubmitted, account.PayoutsEnabled, onboardingUrl = link.Url });
        }
        catch (StripeRequestException exception) { return Results.Problem("Stripe could not prepare payout account setup.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out while preparing payout account setup.", statusCode: 504); }
        catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message }); }
    }

    private static async Task<IResult> RiderPayoutHistory(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user);
        var payouts = await db.AdminPayouts.AsNoTracking().Where(x => x.PayeeType == "Rider" && x.RecipientId == riderId && x.PeriodType != null).OrderByDescending(x => x.CreatedAt).Take(100).Select(x => new { x.Id, x.Amount, x.Status, x.PeriodType, x.PeriodStart, x.PeriodEnd, x.ProviderReference, x.CreatedAt, x.ConfirmedAt, x.Note }).ToListAsync(ct);
        return Results.Ok(payouts);
    }

    private static async Task<IResult> RequestRiderPayout(string periodType, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        if (!periodType.Equals("daily", StringComparison.OrdinalIgnoreCase) && !periodType.Equals("weekly", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "Choose a daily or weekly payout period." });
        var riderId = Actor(user); var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == "Rider" && x.PayeeId == riderId, ct);
        if (!await db.Riders.AnyAsync(x => x.Id == riderId && x.KycStatus == ReviewStatus.Approved, ct)) return Results.Conflict(new { error = "KYC approval is required before requesting a payout." });
        if (account is null || !account.DetailsSubmitted || !account.PayoutsEnabled) return Results.Conflict(new { error = "Complete Stripe payout account setup before requesting a payout." });
        var today = DateTime.UtcNow.Date; DateTime start; DateTime end;
        if (periodType.Equals("daily", StringComparison.OrdinalIgnoreCase)) { start = today.AddDays(-1); end = today; }
        else { var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)); end = monday; start = monday.AddDays(-7); }
        var normalizedPeriod = periodType.Equals("daily", StringComparison.OrdinalIgnoreCase) ? "Daily" : "Weekly";
        var startUtc = new DateTimeOffset(start, TimeSpan.Zero); var endUtc = new DateTimeOffset(end, TimeSpan.Zero);
        var periodStart = DateOnly.FromDateTime(start); var periodEnd = DateOnly.FromDateTime(end);
        var existing = await db.AdminPayouts.SingleOrDefaultAsync(x => x.PayeeType == "Rider" && x.RecipientId == riderId && x.PeriodType == normalizedPeriod && x.PeriodStart == periodStart, ct);
        if (existing is not null && existing.Status is not ("Prepared" or "Stripe:failed" or "Stripe:canceled")) return Results.Ok(new { payout = existing, alreadyRequested = true });
        var deliveredIds = await db.OrderEvents.Where(x => x.ActorId == riderId && x.Status == nameof(OrderStatus.Delivered) && x.OccurredAt >= startUtc && x.OccurredAt < endUtc).Select(x => x.OrderId).Distinct().ToArrayAsync(ct);
        var amount = deliveredIds.Length == 0 ? 0m : await db.Orders.Where(x => deliveredIds.Contains(x.Id) && x.RiderId == riderId && x.Status == OrderStatus.Delivered).SumAsync(x => (decimal?)x.RiderPay, ct) ?? 0m;
        if (amount <= 0) return Results.Conflict(new { error = $"No completed delivery earnings were recorded for this {normalizedPeriod.ToLowerInvariant()} period." });
        var payout = existing ?? new AdminPayout { PayeeType = "Rider", PayeeId = account.StripeAccountId, RecipientId = riderId, Amount = amount, Status = "Prepared", Note = $"Rider {normalizedPeriod.ToLowerInvariant()} payout · {periodStart:yyyy-MM-dd} to {periodEnd:yyyy-MM-dd} UTC", PeriodType = normalizedPeriod, PeriodStart = periodStart, PeriodEnd = periodEnd, CreatedBy = riderId, ProviderAttemptId = Guid.NewGuid() };
        if (existing is null) { db.AdminPayouts.Add(payout); await db.SaveChangesAsync(ct); }
        else if (existing.Status is "Stripe:failed" or "Stripe:canceled") { existing.Status = "Prepared"; existing.ProviderReference = null; existing.ProviderAttemptId = Guid.NewGuid(); await db.SaveChangesAsync(ct); }
        try
        {
            if (string.IsNullOrWhiteSpace(payout.ProviderTransferReference))
            {
                var transfer = await stripe.TransferToConnectedAccountAsync(payout, ct); payout.ProviderTransferReference = transfer.Id; await db.SaveChangesAsync(ct);
            }
            var result = await stripe.PayoutAsync(payout, ct); await db.Entry(payout).ReloadAsync(ct); payout.ProviderReference = result.Id; if (payout.Status == "Prepared") payout.Status = $"Stripe:{result.Status}"; payout.ConfirmedAt = DateTimeOffset.UtcNow;
            db.AuditEntries.Add(new AuditEntry { ActorId = riderId, Action = "Rider payout requested and executed", Resource = $"Payout:{payout.Id};Period:{normalizedPeriod}:{periodStart};Amount:{amount};StripeStatus:{result.Status}" });
            await db.SaveChangesAsync(ct); return Results.Ok(new { payout, alreadyRequested = false });
        }
        catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message, payoutId = payout.Id }); }
        catch (StripeRequestException exception) { return Results.Problem("Stripe did not complete this payout. The prepared payout is saved and can be retried safely.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId, ["payoutId"] = payout.Id }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. The prepared payout is saved and can be retried safely.", statusCode: 502, extensions: new Dictionary<string, object?> { ["payoutId"] = payout.Id }); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. The prepared payout is saved and can be retried safely.", statusCode: 504, extensions: new Dictionary<string, object?> { ["payoutId"] = payout.Id }); }
    }

    private static async Task<IResult> RetryRiderPayout(Guid id, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user); var payout = await db.AdminPayouts.SingleOrDefaultAsync(x => x.Id == id && x.PayeeType == "Rider" && x.RecipientId == riderId, ct);
        if (payout is null) return Results.NotFound();
        if (payout.Status is not ("Prepared" or "Stripe:failed" or "Stripe:canceled")) return Results.Conflict(new { error = "Only a prepared or failed payout can be retried." });
        if (payout.Status is "Stripe:failed" or "Stripe:canceled") { payout.Status = "Prepared"; payout.ProviderReference = null; payout.ProviderAttemptId = Guid.NewGuid(); await db.SaveChangesAsync(ct); }
        try
        {
            if (string.IsNullOrWhiteSpace(payout.ProviderTransferReference)) { var transfer = await stripe.TransferToConnectedAccountAsync(payout, ct); payout.ProviderTransferReference = transfer.Id; await db.SaveChangesAsync(ct); }
            var result = await stripe.PayoutAsync(payout, ct); await db.Entry(payout).ReloadAsync(ct); payout.ProviderReference = result.Id; if (payout.Status == "Prepared") payout.Status = $"Stripe:{result.Status}"; payout.ConfirmedAt = DateTimeOffset.UtcNow;
            db.AuditEntries.Add(new AuditEntry { ActorId = riderId, Action = "Rider payout retried", Resource = $"Payout:{payout.Id};StripeStatus:{result.Status}" }); await db.SaveChangesAsync(ct); return Results.Ok(payout);
        }
        catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message }); }
        catch (StripeRequestException exception) { return Results.Problem("Stripe did not complete this payout. It remains available for a safe retry.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. This payout can be retried safely.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. This payout can be retried safely.", statusCode: 504); }
    }

    private static async Task<IResult> RiderRatings(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        var riderId = Actor(user);
        var ratings = await db.RiderRatings.AsNoTracking().Where(x => x.RiderId == riderId).OrderByDescending(x => x.Id).Take(100).Select(x => new { x.Id, x.OrderId, x.Score, x.Feedback }).ToListAsync(ct);
        return Results.Ok(new { average = ratings.Count == 0 ? 0m : Math.Round(ratings.Average(x => (decimal)x.Score), 2), total = ratings.Count, ratings });
    }
    private static async Task<IResult> CreateSettlement(SettlementBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider") && !IsAdmin(user)) return Results.Forbid();
        if (body.ExpectedAmount <= 0 || body.CollectedAmount <= 0 || body.CollectedAmount != body.ExpectedAmount) return Results.BadRequest(new { error = "Settlement amounts must be positive and collected cash must match the expected handover amount." });
        var riderId = Actor(user);
        if (!IsAdmin(user) && body.RiderId != riderId) return Results.Forbid();
        var targetRiderId = IsAdmin(user) ? body.RiderId : riderId;
        var settlementStoreId = body.StoreId;
        if (!IsAdmin(user) && string.IsNullOrWhiteSpace(settlementStoreId)) return Results.BadRequest(new { error = "Select the store where cash is being handed over." });
        if (!string.IsNullOrWhiteSpace(settlementStoreId) && !await db.Stores.AnyAsync(x => x.IsOpen && (x.Id.ToString() == settlementStoreId || x.Name == settlementStoreId), ct)) return Results.BadRequest(new { error = "Selected store was not found or is closed." });
        var codCollected = await db.Orders.Where(x => x.RiderId == targetRiderId && x.Status == OrderStatus.Delivered && x.PaymentMethod == "COD").SumAsync(x => (decimal?)x.Total, ct) ?? 0;
        var alreadySubmitted = await db.CashSettlements.Where(x => x.RiderId == targetRiderId).SumAsync(x => (decimal?)x.CollectedAmount, ct) ?? 0;
        if (body.CollectedAmount > codCollected - alreadySubmitted) return Results.Conflict(new { error = "Settlement exceeds outstanding delivered COD cash." });
        var s = new CashSettlement { RiderId = targetRiderId, StoreId = settlementStoreId, ExpectedAmount = body.ExpectedAmount, CollectedAmount = body.CollectedAmount };
        db.CashSettlements.Add(s); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/settlements/{s.Id}", s);
    }
    private static async Task<IResult> Settle(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var s = await db.CashSettlements.FindAsync([id], ct); if (s is null) return Results.NotFound(); if (s.SettledAt is not null) return Results.Conflict(new { error = "Settlement is already reconciled." }); s.SettledAmount = s.CollectedAmount; s.SettledAt = DateTimeOffset.UtcNow; s.SettledBy = Actor(user); await db.SaveChangesAsync(ct); return Results.Ok(new { s.Id, s.RiderId, s.StoreId, s.ExpectedAmount, s.CollectedAmount, s.SettledAmount, s.CreatedAt, s.SettledAt, s.SettledBy }); }
    private static IResult RequestWithdrawal(ClaimsPrincipal user) => user.IsInRole("Rider") ? Results.StatusCode(StatusCodes.Status503ServiceUnavailable) : Results.Forbid();
    private static async Task<IResult> ListSettlements(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        IQueryable<CashSettlement> query;
        if (user.IsInRole("Rider")) query = db.CashSettlements.Where(x => x.RiderId == Actor(user));
        else if (IsAdmin(user) || user.IsInRole("Manager")) query = db.CashSettlements;
        else return Results.Forbid();
        var rows = await query.OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.RiderId, x.StoreId, x.ExpectedAmount, x.CollectedAmount, x.SettledAmount, x.CreatedAt, x.SettledAt, x.SettledBy }).ToListAsync(ct);
        return Results.Ok(rows);
    }
    private static async Task<IResult> Reports(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); return Results.Ok(new { totalOrders = await db.Orders.CountAsync(ct), deliveredOrders = await db.Orders.CountAsync(x => x.Status == OrderStatus.Delivered, ct), sales = await db.Orders.Where(x => x.PaymentCompleted || x.PaymentMethod == "COD").SumAsync(x => (decimal?)x.Total, ct) ?? 0, complaints = await db.Complaints.CountAsync(ct), refunds = await db.Refunds.SumAsync(x => (decimal?)x.Amount, ct) ?? 0, riders = await db.Riders.CountAsync(ct), shifts = await db.StaffShifts.CountAsync(ct) }); }
    private static async Task<IResult> Coupons(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (IsAdmin(user)) return Results.Ok(await db.Coupons.OrderByDescending(item => item.StartsAt).ToListAsync(ct));
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var customerId = Actor(user); var now = DateTimeOffset.UtcNow; var hasOrders = await db.Orders.AnyAsync(item => item.CustomerId == customerId && item.Status != OrderStatus.Cancelled, ct); var recentOrders = await db.Orders.AnyAsync(item => item.CustomerId == customerId && item.Status != OrderStatus.Cancelled && item.CreatedAt >= now.AddDays(-30), ct);
        var candidates = await db.Coupons.Where(item => item.IsActive && item.StartsAt <= DateTimeOffset.UtcNow && item.ExpiresAt > DateTimeOffset.UtcNow && (!item.NewCustomersOnly || !hasOrders)).ToListAsync(ct);
        var available = new List<object>();
        foreach (var coupon in candidates)
        {
            var campaign = await db.AdminCampaigns.SingleOrDefaultAsync(item => item.CouponCode == coupon.Code, ct);
            if (campaign is not null && (!campaign.IsActive || campaign.StartsAt > now || campaign.EndsAt <= now)) continue;
            var audience = campaign?.Audience ?? "All";
            var audienceEligible = audience switch { "All" => true, "NewCustomers" => !hasOrders, "ReturningCustomers" => hasOrders && recentOrders, "InactiveCustomers" => hasOrders && !recentOrders, _ => false };
            var uses = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id, ct);
            var customerUses = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id && item.CustomerId == customerId, ct);
            if ((!coupon.MaxRedemptions.HasValue || uses < coupon.MaxRedemptions.Value) && customerUses < coupon.MaxPerCustomer && (!coupon.NewCustomersOnly || !hasOrders) && audienceEligible)
                available.Add(new { coupon.Code, coupon.Amount, coupon.MinimumOrderValue, coupon.ExpiresAt, coupon.Campaign, coupon.NewCustomersOnly, audience });
        }
        return Results.Ok(available);
    }
    private static async Task<IResult> ValidateCoupon(CouponValidationBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        if (body.Subtotal <= 0 || string.IsNullOrWhiteSpace(body.Code)) return Results.BadRequest(new { error = "Enter a coupon code and a valid basket subtotal." });
        var coupon = await db.Coupons.SingleOrDefaultAsync(item => item.Code == body.Code.Trim().ToUpperInvariant() && item.IsActive && item.StartsAt <= DateTimeOffset.UtcNow && item.ExpiresAt > DateTimeOffset.UtcNow, ct);
        if (coupon is null) return Results.NotFound(new { error = "This coupon is invalid or expired." });
        if (body.Subtotal < coupon.MinimumOrderValue) return Results.BadRequest(new { error = $"This coupon requires a minimum basket of ₹{coupon.MinimumOrderValue:0.00}." });
        var now = DateTimeOffset.UtcNow;
        var campaign = await db.AdminCampaigns.SingleOrDefaultAsync(item => item.CouponCode == coupon.Code, ct);
        if (campaign is not null && (!campaign.IsActive || campaign.StartsAt > now || campaign.EndsAt <= now)) return Results.Conflict(new { error = "This campaign is not active right now." });
        var uses = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id, ct);
        var customerUses = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id && item.CustomerId == Actor(user), ct);
        var hasOrders = await db.Orders.AnyAsync(item => item.CustomerId == Actor(user) && item.Status != OrderStatus.Cancelled, ct);
        var recentOrders = await db.Orders.AnyAsync(item => item.CustomerId == Actor(user) && item.Status != OrderStatus.Cancelled && item.CreatedAt >= now.AddDays(-30), ct);
        var audience = campaign?.Audience ?? "All";
        var audienceEligible = audience switch { "All" => true, "NewCustomers" => !hasOrders, "ReturningCustomers" => hasOrders && recentOrders, "InactiveCustomers" => hasOrders && !recentOrders, _ => false };
        if ((coupon.MaxRedemptions.HasValue && uses >= coupon.MaxRedemptions.Value) || customerUses >= coupon.MaxPerCustomer || (coupon.NewCustomersOnly && hasOrders) || !audienceEligible)
            return Results.Conflict(new { error = "This offer has reached its redemption limit or is not available for your account." });
        return Results.Ok(new { code = coupon.Code, subtotal = body.Subtotal, discount = Math.Min(coupon.Amount, body.Subtotal), payable = Math.Max(0, body.Subtotal - coupon.Amount) });
    }
    private static async Task<IResult> CreateCoupon(CouponBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Code) || body.Amount <= 0 || body.MinimumOrderValue < 0 || body.ExpiresAt <= body.StartsAt || body.MaxRedemptions is < 1 || body.MaxPerCustomer < 1) return Results.BadRequest(new { error = "Coupon dates, amounts, and redemption limits must be valid." }); var c = new Coupon { Code = body.Code.Trim().ToUpperInvariant(), Amount = body.Amount, MinimumOrderValue = body.MinimumOrderValue, StartsAt = body.StartsAt, ExpiresAt = body.ExpiresAt, MaxRedemptions = body.MaxRedemptions, MaxPerCustomer = body.MaxPerCustomer, NewCustomersOnly = body.NewCustomersOnly, Campaign = body.Campaign }; db.Coupons.Add(c); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/coupons/{c.Id}", c); }
    private static async Task<IResult> CouponHistory(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => user.IsInRole("Customer") ? Results.Ok(await db.CouponRedemptions.Where(item => item.CustomerId == Actor(user)).OrderByDescending(item => item.RedeemedAt).Select(item => new { item.Id, code = db.Coupons.Where(coupon => coupon.Id == item.CouponId).Select(coupon => coupon.Code).FirstOrDefault(), item.Discount, item.RedeemedAt, item.OrderId }).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> CheckoutRules(MintoDbContext db, CancellationToken ct) => Results.Ok(await db.CheckoutRules.FindAsync([1], ct) ?? new CheckoutRule());
    private static async Task<IResult> SaveCheckoutRules(CheckoutRuleBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        if (body.DeliveryCharge < 0 || body.HandlingCharge < 0 || body.FreeDeliveryMinimum < 0 || body.ReferralWalletCredit < 0 || body.MinimumScheduleMinutes < 0 || body.MaximumScheduleDays is < 1 or > 30 || body.ScheduleIntervalMinutes is < 15 or > 240)
            return Results.BadRequest(new { error = "Checkout fees and delivery scheduling rules are invalid." });
        var rule = await db.CheckoutRules.FindAsync([1], ct) ?? new CheckoutRule();
        rule.DeliveryCharge = body.DeliveryCharge; rule.HandlingCharge = body.HandlingCharge; rule.FreeDeliveryMinimum = body.FreeDeliveryMinimum; rule.ReferralWalletCredit = body.ReferralWalletCredit; rule.MinimumScheduleMinutes = body.MinimumScheduleMinutes; rule.MaximumScheduleDays = body.MaximumScheduleDays; rule.ScheduleIntervalMinutes = body.ScheduleIntervalMinutes;
        db.CheckoutRules.Update(rule); await db.SaveChangesAsync(ct); return Results.Ok(rule);
    }
    private static async Task<IResult> CustomerWallet(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var customerId = Actor(user);
        var wallet = await db.CustomerWallets.FindAsync([customerId], ct);
        var entries = await db.WalletEntries.Where(item => item.CustomerId == customerId).OrderByDescending(item => item.CreatedAt).Take(100).ToListAsync(ct);
        return Results.Ok(new { balance = wallet?.Balance ?? 0m, entries });
    }
    private static async Task<IResult> StartWalletTopup(WalletTopupBody body, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        if (body.Amount is < 100 or > 10000 || decimal.Round(body.Amount, 2) != body.Amount) return Results.BadRequest(new { error = "Choose a wallet top-up between ₹100 and ₹10,000 with no more than two decimal places." });
        var topupId = Guid.NewGuid();
        try
        {
            var session = await stripe.CreateWalletTopupSessionAsync(Actor(user), topupId, body.Amount, ct);
            return Results.Ok(new { topupId, sessionId = session.Id, url = session.Url, amount = body.Amount, status = "PendingPayment" });
        }
        catch (InvalidOperationException error) { return Results.Problem(statusCode: 503, title: "Wallet top-up is not configured", detail: error.Message); }
        catch (HttpRequestException error) { return Results.Problem(statusCode: 503, title: "Wallet payment provider is unavailable", detail: error.Message); }
    }
    private static async Task<IResult> Referrals(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var customerId = Actor(user);
        var codeRow = await db.Referrals.FirstOrDefaultAsync(item => item.ReferrerId == customerId && item.ReferredCustomerId == null, ct);
        if (codeRow is null) { codeRow = new Referral { ReferrerId = customerId, Code = $"MINTO{Guid.NewGuid():N}"[..15].ToUpperInvariant(), Status = "Active" }; db.Referrals.Add(codeRow); await db.SaveChangesAsync(ct); }
        var history = await db.Referrals.Where(item => item.ReferrerId == customerId && item.ReferredCustomerId != null).OrderByDescending(item => item.Id).ToListAsync(ct);
        var claimed = await db.Referrals.Where(item => item.ReferredCustomerId == customerId).Select(item => item.Code).FirstOrDefaultAsync(ct);
        return Results.Ok(new { code = codeRow.Code, claimedCode = claimed, history });
    }
    private static async Task<IResult> ClaimReferral(ReferralClaimBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Customer")) return Results.Forbid();
        var customerId = Actor(user); var code = body.Code.Trim().ToUpperInvariant();
        var source = await db.Referrals.FirstOrDefaultAsync(item => item.ReferredCustomerId == null && item.Code == code, ct);
        if (source is null) return Results.NotFound(new { error = "Referral code was not found." });
        if (source.Status == "Disabled") return Results.Conflict(new { error = "This referral code is no longer active." });
        if (source.ReferrerId == customerId) return Results.BadRequest(new { error = "You cannot use your own referral code." });
        if (await db.Referrals.AnyAsync(item => item.ReferredCustomerId == customerId, ct)) return Results.Conflict(new { error = "A referral code has already been applied to this account." });
        if (await db.Orders.AnyAsync(item => item.CustomerId == customerId, ct)) return Results.Conflict(new { error = "Referral codes must be applied before your first order." });
        var claim = new Referral { ReferrerId = source.ReferrerId, Code = source.Code, ReferredCustomerId = customerId, Status = "Pending" };
        db.Referrals.Add(claim); await db.SaveChangesAsync(ct); return Results.Ok(new { claim.Code, claim.PointsAwarded });
    }
    private static async Task<IResult> Loyalty(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.LoyaltyAccounts.FindAsync([Actor(user)], ct) ?? new LoyaltyAccount { CustomerId = Actor(user), Points = 0 });
    private static async Task<IResult> RedeemPoints(RedeemBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var a = await db.LoyaltyAccounts.FindAsync([Actor(user)], ct) ?? new LoyaltyAccount { CustomerId = Actor(user) }; if (body.Points < 1 || a.Points < body.Points) return Results.BadRequest(new { error = "Insufficient loyalty points." }); a.Points -= body.Points; db.LoyaltyAccounts.Update(a); await db.SaveChangesAsync(ct); return Results.Ok(a); }
    private static async Task<IResult> SubscribePush(PushBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var s = new PushSubscription { UserId = Actor(user), Endpoint = body.Endpoint, Platform = body.Platform }; db.PushSubscriptions.Add(s); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/push-subscriptions/{s.Id}", s); }
    private static IResult Permissions(ClaimsPrincipal user) => Results.Ok(new { userId = Actor(user), role = user.FindFirstValue(ClaimTypes.Role), permissions = user.FindAll(ClaimTypes.Role).Select(x => x.Value).Distinct().ToArray() });
    private static async Task<IResult> Quality(Guid id, QualityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid(); var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Picker") && (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct))) return Results.Forbid(); if (body.ConfirmedWeight is < 0) return Results.BadRequest(new { error = "Confirmed weight cannot be negative." }); var q = new QualityCheck { OrderId = id, PickerId = Actor(user), FreshnessPassed = body.FreshnessPassed, DamageFree = body.DamageFree, ConfirmedWeight = body.ConfirmedWeight, PhotoData = body.PhotoData, PackingComplete = body.PackingComplete }; db.QualityChecks.Add(q); await db.SaveChangesAsync(ct); return Results.Ok(q); }
    private static async Task<IResult> HandoverOrder(Guid id, HandoverBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid(); var o = await db.Orders.FindAsync([id], ct); if (o is null) return Results.NotFound(); if (user.IsInRole("Picker") && (o.PickerId != Actor(user) || !await CanPickerAccessStore(o, db, user, ct))) return Results.Forbid(); if (o.Status != OrderStatus.ArrivedAtStore || string.IsNullOrWhiteSpace(o.RiderId) || !string.Equals(o.RiderId, body.RiderId, StringComparison.Ordinal)) return Results.Conflict(new { error = "The assigned rider must confirm arrival at the store before handover." }); if (string.IsNullOrWhiteSpace(body.PickupOtp) || body.PickupOtp != o.PickupCode) return Results.BadRequest(new { error = "Pickup code verification failed." }); if (await db.Handovers.AnyAsync(x => x.OrderId == id, ct)) return Results.Conflict(new { error = "This package has already been handed over." }); var h = new Domain.Handover { OrderId = id, PickerId = Actor(user), RiderId = body.RiderId, SignatureData = body.SignatureData, PickupOtp = body.PickupOtp }; db.Handovers.Add(h); await db.SaveChangesAsync(ct); return Results.Ok(h); }
    private static async Task<IResult> SavePackages(Guid id, PackagesBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !IsAdmin(user)) return Results.Forbid();
        var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (user.IsInRole("Picker") && (order.PickerId != Actor(user) || !await CanPickerAccessStore(order, db, user, ct))) return Results.Forbid();
        if (order.Status is not (OrderStatus.Picked or OrderStatus.Packed)) return Results.Conflict(new { error = "Finish picking before assigning products to packages." });
        if (body.Packages.Count is < 1 or > 20 || body.Packages.Any(x => string.IsNullOrWhiteSpace(x.Id))) return Results.BadRequest(new { error = "Provide between 1 and 20 identified packages." });
        var lineIds = order.Lines.Where(x => x.PickedQuantity > 0).Select(x => x.Id).ToHashSet();
        var assigned = body.Packages.SelectMany(x => x.ItemIds).ToList();
        if (assigned.Any(x => !lineIds.Contains(x)) || assigned.Count != lineIds.Count || assigned.Distinct().Count() != lineIds.Count) return Results.BadRequest(new { error = "Assign each order item to exactly one package." });
        order.PackagesJson = System.Text.Json.JsonSerializer.Serialize(body.Packages, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        await db.SaveChangesAsync(ct);
        return Results.Ok(body.Packages);
    }
    private static async Task<bool> CanPickerAccessStore(Order order, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var actor = Actor(user);
        var shift = await db.StaffShifts.Where(x => x.StaffId == actor && x.Role == "Picker" && x.Status == AttendanceStatus.CheckedIn).OrderByDescending(x => x.StartsAt).FirstOrDefaultAsync(ct);
        return shift is not null && order.StoreId == shift.StoreId;
    }
    private static async Task<IResult> RiderIssue(RiderIssueBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Rider")) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.Description) || body.Description.Trim().Length > 2000 || string.IsNullOrWhiteSpace(body.Type)) return Results.BadRequest(new { error = "Choose a request type and describe what happened (up to 2,000 characters)." });
        var x = new Domain.RiderIssue { RiderId = Actor(user), OrderId = body.OrderId, Type = body.Type.Trim(), Description = body.Description.Trim() }; db.RiderIssues.Add(x);
        if (string.Equals(x.Type, "Emergency", StringComparison.OrdinalIgnoreCase))
        {
            var responders = await db.IdentityAccounts.Where(account => account.Role == "Admin" || account.Role == "Manager").Select(account => account.Id).ToListAsync(ct);
            foreach (var responder in responders) db.Notifications.Add(new Notification { UserId = responder, Title = "Rider emergency alert", Message = $"Emergency alert from rider {x.RiderId}: {x.Description}", Type = "RiderEmergency" });
            db.AuditEntries.Add(new AuditEntry { ActorId = x.RiderId, Action = "Rider emergency alert submitted", Resource = $"RiderIssue:{x.Id};Order:{x.OrderId}" });
        }
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/rider-issues/{x.Id}", x);
    }
    private static async Task<IResult> ResolveRiderIssue(Guid id, RiderIssueResolutionBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        var issue = await db.RiderIssues.FindAsync([id], ct); if (issue is null) return Results.NotFound();
        if (issue.Status == ComplaintStatus.Resolved) return Results.Conflict(new { error = "This request has already been resolved." });
        if (string.IsNullOrWhiteSpace(body.Resolution) || body.Resolution.Trim().Length > 2000) return Results.BadRequest(new { error = "Enter a resolution message (up to 2,000 characters)." });
        issue.Status = ComplaintStatus.Resolved; issue.Resolution = body.Resolution.Trim(); issue.ResolvedBy = Actor(user); issue.ResolvedAt = DateTimeOffset.UtcNow;
        db.Notifications.Add(new Notification { UserId = issue.RiderId, Title = "Rider support update", Message = issue.Resolution, Type = "RiderSupportReply" });
        await db.SaveChangesAsync(ct); return Results.Ok(issue);
    }
    private static async Task<IResult> ListRiderIssues(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var query = db.RiderIssues.AsNoTracking().AsQueryable();
        if (user.IsInRole("Rider")) query = query.Where(x => x.RiderId == Actor(user));
        else if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid();
        return Results.Ok(await query.OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct));
    }
    private static async Task<IResult> RiderRating(RatingBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (body.Score is < 1 or > 5) return Results.BadRequest(new { error = "Score must be between 1 and 5." }); var order = await db.Orders.FindAsync([body.OrderId], ct); if (order is null) return Results.NotFound(); if (order.CustomerId != Actor(user)) return Results.Forbid(); if (order.Status != OrderStatus.Delivered || order.RiderId is null) return Results.Conflict(new { error = "Rate a completed delivery." }); if (order.RiderId != body.RiderId) return Results.BadRequest(new { error = "The rider is not assigned to this order." }); var x = new Domain.RiderRating { OrderId = body.OrderId, CustomerId = Actor(user), RiderId = body.RiderId, Score = body.Score, Feedback = body.Feedback }; db.RiderRatings.Add(x); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> Reminders(string id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Actor(user) == id || IsAdmin(user) ? Results.Ok(await db.VehicleReminders.Where(x => x.RiderId == id && !x.Completed).OrderBy(x => x.DueDate).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> AddAddress(AddressBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Label) || string.IsNullOrWhiteSpace(body.Address)) return Results.BadRequest(); if (body.IsDefault) { foreach (var saved in await db.CustomerAddresses.Where(a => a.CustomerId == Actor(user)).ToListAsync(ct)) saved.IsDefault = false; } var x = new CustomerAddress { CustomerId = Actor(user), Label = body.Label.Trim(), Address = body.Address.Trim(), Latitude = body.Latitude, Longitude = body.Longitude, IsDefault = body.IsDefault, ReceiverName = body.ReceiverName?.Trim(), ReceiverPhone = body.ReceiverPhone?.Trim() }; db.CustomerAddresses.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/addresses/{x.Id}", x); }
    private static async Task<IResult> Addresses(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.CustomerAddresses.Where(x => x.CustomerId == Actor(user)).ToListAsync(ct));
    private static async Task<IResult> UpdateAddress(Guid id, AddressBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Label) || string.IsNullOrWhiteSpace(body.Address)) return Results.BadRequest(new { error = "Address label and full address are required." }); var customerId = Actor(user); var address = await db.CustomerAddresses.SingleOrDefaultAsync(item => item.Id == id && item.CustomerId == customerId, ct); if (address is null) return Results.NotFound(); if (body.IsDefault) foreach (var other in await db.CustomerAddresses.Where(item => item.CustomerId == customerId && item.Id != id).ToListAsync(ct)) other.IsDefault = false; address.Label = body.Label.Trim(); address.Address = body.Address.Trim(); address.Latitude = body.Latitude; address.Longitude = body.Longitude; address.IsDefault = body.IsDefault; address.ReceiverName = body.ReceiverName?.Trim(); address.ReceiverPhone = body.ReceiverPhone?.Trim(); await db.SaveChangesAsync(ct); return Results.Ok(address); }
    private static async Task<IResult> RemoveAddress(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); var customerId = Actor(user); var address = await db.CustomerAddresses.SingleOrDefaultAsync(item => item.Id == id && item.CustomerId == customerId, ct); if (address is null) return Results.NotFound(); var wasDefault = address.IsDefault; db.CustomerAddresses.Remove(address); if (wasDefault && await db.CustomerAddresses.AnyAsync(item => item.CustomerId == customerId && item.Id != id, ct)) { var next = await db.CustomerAddresses.Where(item => item.CustomerId == customerId && item.Id != id).OrderBy(item => item.Label).FirstAsync(ct); next.IsDefault = true; } await db.SaveChangesAsync(ct); return Results.NoContent(); }
    private static async Task<IResult> Wishlist(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.WishlistItems.Where(x => x.CustomerId == Actor(user)).OrderByDescending(x => x.CreatedAt).ToListAsync(ct));
    private static async Task<IResult> AddWishlist(GuidProductBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var customerId = Actor(user); if (!await db.WishlistItems.AnyAsync(x => x.CustomerId == customerId && x.ProductId == body.ProductId, ct)) { db.WishlistItems.Add(new WishlistItem { CustomerId = customerId, ProductId = body.ProductId }); await db.SaveChangesAsync(ct); } return Results.Ok(await db.WishlistItems.SingleAsync(x => x.CustomerId == customerId && x.ProductId == body.ProductId, ct)); }
    private static async Task<IResult> RemoveWishlist(Guid productId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var item = await db.WishlistItems.SingleOrDefaultAsync(x => x.CustomerId == Actor(user) && x.ProductId == productId, ct); if (item is null) return Results.NotFound(); db.WishlistItems.Remove(item); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    private static async Task<IResult> ProductReview(ReviewProductBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (body.Score is < 1 or > 5) return Results.BadRequest(new { error = "Score must be between 1 and 5." }); var order = await db.Orders.FindAsync([body.OrderId], ct); if (order is null) return Results.NotFound(); if (order.CustomerId != Actor(user)) return Results.Forbid(); if (order.Status != OrderStatus.Delivered) return Results.Conflict(new { error = "Product reviews are available after delivery." }); if (!await db.OrderLines.AnyAsync(line => line.OrderId == body.OrderId && line.ProductId == body.ProductId, ct)) return Results.BadRequest(new { error = "The product was not included in this order." }); if (await db.ProductReviews.AnyAsync(review => review.OrderId == body.OrderId && review.ProductId == body.ProductId && review.CustomerId == Actor(user), ct)) return Results.Conflict(new { error = "This product has already been reviewed for this order." }); var x = new Domain.ProductReview { ProductId = body.ProductId, OrderId = body.OrderId, CustomerId = Actor(user), Score = body.Score, Comment = body.Comment?.Trim() }; db.ProductReviews.Add(x); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> Subscription(SubscriptionBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.ProductName) || body.Quantity < 1 || body.Quantity > 100 || body.Frequency is not ("Daily" or "Weekly" or "Monthly") || body.NextDelivery <= DateTimeOffset.UtcNow) return Results.BadRequest(new { error = "Provide a product, valid quantity, frequency and future delivery date." }); var x = new CustomerSubscription { CustomerId = Actor(user), ProductName = body.ProductName, Quantity = body.Quantity, Frequency = body.Frequency, NextDelivery = body.NextDelivery }; db.Subscriptions.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/subscriptions/{x.Id}", x); }
    private static async Task<IResult> Subscriptions(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.Subscriptions.Where(x => x.CustomerId == Actor(user)).ToListAsync(ct));
    private static async Task<IResult> Support(SupportBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Message) || body.Message.Trim().Length > 4000) return Results.BadRequest(new { error = "Enter a message of 1–4,000 characters." }); if (body.OrderId is not null && !await db.Orders.AnyAsync(o => o.Id == body.OrderId && o.CustomerId == Actor(user), ct)) return Results.Forbid(); var x = new SupportMessage { CustomerId = Actor(user), OrderId = body.OrderId, Message = body.Message.Trim() }; db.SupportMessages.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/support/{x.Id}", x); }
    private static async Task<IResult> SupportList(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.SupportMessages.OrderBy(x => x.SentAt).ToListAsync(ct)) : Results.Ok(await db.SupportMessages.Where(x => x.CustomerId == Actor(user)).OrderBy(x => x.SentAt).ToListAsync(ct));
    private static async Task<IResult> SupportReply(Guid id, SupportBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var anchor = await db.SupportMessages.FindAsync([id], ct);
        if (anchor is null) return Results.NotFound();
        var customer = user.IsInRole("Customer");
        var staff = IsAdmin(user) || user.IsInRole("Manager");
        if (!customer && !staff) return Results.Forbid();
        if (customer && anchor.CustomerId != Actor(user)) return Results.NotFound();
        if (string.IsNullOrWhiteSpace(body.Message) || body.Message.Trim().Length > 4000) return Results.BadRequest(new { error = "Enter a message of 1–4,000 characters." });
        var reply = new SupportMessage { CustomerId = anchor.CustomerId, OrderId = anchor.OrderId, Message = body.Message.Trim(), FromAgent = staff };
        db.SupportMessages.Add(reply);
        if (staff) db.Notifications.Add(new Notification { UserId = anchor.CustomerId, Title = "Customer support replied", Message = "A Minto support agent replied to your request. Open Customer Support to read it.", Type = "SupportReply" });
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/features/support/{reply.Id}", reply);
    }
    private static async Task<IResult> Payment(PaymentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!user.IsInRole("Customer")) return Results.Forbid(); if (body.Amount <= 0) return Results.BadRequest(new { error = "Payment amount must be positive." }); var order = await db.Orders.FindAsync([body.OrderId], ct); if (order is null) return Results.NotFound(); if (order.CustomerId != Actor(user)) return Results.Forbid(); if (body.Amount != order.Total || body.Method != order.PaymentMethod) return Results.BadRequest(); var existing = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == order.Id, ct); if (existing is not null) return Results.Ok(existing); var x = new PaymentRecord { OrderId = body.OrderId, CustomerId = Actor(user), Method = body.Method, Amount = body.Amount, Status = body.Method == "COD" ? "PendingAtDelivery" : "Pending" }; db.Payments.Add(x); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> CancelOrder(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var o = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == Actor(user), ct); if (o is null) return Results.NotFound(); if (o.Status is not (OrderStatus.Placed or OrderStatus.Picking)) return Results.BadRequest(new { error = "Order can no longer be cancelled." }); o.Status = OrderStatus.Cancelled; o.CancellationReason = "Cancelled by customer"; o.CancelledBy = Actor(user); o.CancelledAt = DateTimeOffset.UtcNow; o.Version++; foreach (var l in o.Lines) { if (!string.IsNullOrWhiteSpace(o.StoreId)) { var storeStock = await db.StoreInventory.FindAsync([l.ProductId, o.StoreId], ct); if (storeStock is not null) { storeStock.Available += l.Quantity; storeStock.Reserved = Math.Max(0, storeStock.Reserved - l.Quantity); storeStock.Version++; } } else { var stock = await db.Inventory.FindAsync([l.ProductId], ct); if (stock is not null) { stock.Available += l.Quantity; stock.Reserved = Math.Max(0, stock.Reserved - l.Quantity); stock.Version++; } } } if (o.WalletApplied > 0) { var wallet = await db.CustomerWallets.FindAsync([o.CustomerId], ct) ?? new CustomerWallet { CustomerId = o.CustomerId }; wallet.Balance += o.WalletApplied; db.CustomerWallets.Update(wallet); db.WalletEntries.Add(new WalletEntry { CustomerId = o.CustomerId, OrderId = o.Id, Amount = o.WalletApplied, Type = "OrderRefund", Description = "Wallet returned after order cancellation" }); } db.OrderEvents.Add(new OrderEvent { OrderId = o.Id, Status = "Cancelled", ActorId = Actor(user), Note = o.CancellationReason }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Customer cancelled order", Resource = $"Order:{o.Id};Store:{o.StoreId};Reason:{o.CancellationReason}" }); await db.SaveChangesAsync(ct); return Results.Ok(o); }
    private static async Task<IResult> Preferences(PreferenceBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var x = await db.CustomerPreferences.FindAsync([Actor(user)], ct) ?? new CustomerPreference { CustomerId = Actor(user) }; x.Language = body.Language; x.DarkMode = body.DarkMode; x.PushEnabled = body.PushEnabled; db.CustomerPreferences.Update(x); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> GetPreferences(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.CustomerPreferences.FindAsync([Actor(user)], ct) ?? new CustomerPreference { CustomerId = Actor(user) });
    private static async Task<IResult> Stores(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (user.IsInRole("Manager"))
        {
            var storeId = user.FindFirstValue("store_id");
            if (!Guid.TryParse(storeId, out var storeGuid)) return Results.Forbid();
            var assignedStore = await db.Stores.Where(x => x.Id == storeGuid).ToListAsync(ct);
            return assignedStore.Count == 0 ? Results.Forbid() : Results.Ok(assignedStore);
        }
        return Results.Ok(await db.Stores.ToListAsync(ct));
    }
    private static async Task<IResult> Serviceability(decimal latitude, decimal longitude, MintoDbContext db, CancellationToken ct)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180) return Results.BadRequest(new { error = "Coordinates are outside valid ranges." });
        var stores = await db.Stores.Where(store => store.IsOpen).ToListAsync(ct);
        var cities = await db.Cities.Where(city => city.IsActive).ToListAsync(ct);
        var activeCityIds = cities.Select(city => city.Id).ToList();
        var zones = await db.ServiceZones.ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var eligible = stores.Select(store => new
        {
            store.Id, store.Name, store.Address,
            DistanceKm = DistanceKm((double)latitude, (double)longitude, (double)store.Latitude, (double)store.Longitude),
            IsOpenNow = IsWithinStoreHours(store, StoreLocalTime(store, zones, cities, now)),
            store.DeliveryRadiusKm,
            Coverage = HasConfiguredZone(zones, store.Id.ToString()) ? zones.Where(zone => zone.StoreId == store.Id.ToString() && zone.IsActive && activeCityIds.Contains(zone.CityId)).Any(zone => ServiceZoneBoundary.Contains(zone.BoundaryGeoJson, latitude, longitude)) : (decimal)DistanceKm((double)latitude, (double)longitude, (double)store.Latitude, (double)store.Longitude) <= store.DeliveryRadiusKm
        }).Where(store => store.IsOpenNow && store.Coverage)
          .OrderBy(store => store.DistanceKm).ToArray();
        var closest = eligible.FirstOrDefault();
        return Results.Ok(new { serviceable = closest is not null, store = closest, checkedAt = DateTimeOffset.UtcNow });
    }
    private static bool ValidCoordinates(decimal latitude, decimal longitude) => latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    private static async Task<IResult> ServiceabilityForAddress(string address, MintoDbContext db, AddressGeocodingService geocoder, Microsoft.AspNetCore.Hosting.IWebHostEnvironment environment, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(address)) return Results.BadRequest(new { error = "Enter your complete delivery address." });
        var stores = await db.Stores.Where(store => store.IsOpen).ToListAsync(ct);
        var cities = await db.Cities.Where(city => city.IsActive).ToListAsync(ct);
        var activeCityIds = cities.Select(city => city.Id).ToList();
        var zones = await db.ServiceZones.ToListAsync(ct);
        GeocodedAddress? location = null;
        var usedLocalStoreMatch = false;
        if (environment.IsDevelopment())
        {
            var localStore = FindLocalStoreAddressMatch(address, stores);
            if (localStore is not null && ValidCoordinates(localStore.Latitude, localStore.Longitude))
            {
                location = new GeocodedAddress(localStore.Latitude, localStore.Longitude, $"{address} (local demo location near {localStore.Name})");
                usedLocalStoreMatch = true;
            }
        }
        if (location is null)
        {
            try { location = await geocoder.FindAsync(address, ct); }
            catch (HttpRequestException) when (!environment.IsDevelopment()) { return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Address lookup is temporarily unavailable."); }
            catch (HttpRequestException) { }
        }
        if (location is null) return Results.BadRequest(new { error = "We could not find that address. Add the area, town and PIN code, then try again." });
        if (!ValidCoordinates(location.Latitude, location.Longitude)) return Results.BadRequest(new { error = "The address resolved to invalid coordinates. Check the store location or enter a more specific delivery address." });
        var now = DateTimeOffset.UtcNow;
        var eligible = stores.Select(store => new
        {
            store.Id, store.Name, store.Address,
            DistanceKm = DistanceKm((double)location.Latitude, (double)location.Longitude, (double)store.Latitude, (double)store.Longitude),
            IsOpenNow = usedLocalStoreMatch || IsWithinStoreHours(store, StoreLocalTime(store, zones, cities, now)),
            store.DeliveryRadiusKm,
            Coverage = HasConfiguredZone(zones, store.Id.ToString()) ? zones.Where(zone => zone.StoreId == store.Id.ToString() && zone.IsActive && activeCityIds.Contains(zone.CityId)).Any(zone => ServiceZoneBoundary.Contains(zone.BoundaryGeoJson, location.Latitude, location.Longitude)) : (decimal)DistanceKm((double)location.Latitude, (double)location.Longitude, (double)store.Latitude, (double)store.Longitude) <= store.DeliveryRadiusKm
        }).Where(store => store.IsOpenNow && store.Coverage)
          .OrderBy(store => store.DistanceKm).ToArray();
        var closest = eligible.FirstOrDefault();
        return Results.Ok(new { serviceable = closest is not null, resolvedAddress = location.DisplayName, latitude = location.Latitude, longitude = location.Longitude, store = closest, checkedAt = DateTimeOffset.UtcNow });
    }
    private static bool HasConfiguredZone(IEnumerable<ServiceZone> zones, string storeId) => zones.Any(zone => zone.StoreId == storeId);
    private static TimeOnly StoreLocalTime(StoreBranch store, IEnumerable<ServiceZone> zones, IEnumerable<City> cities, DateTimeOffset instant)
    {
        var cityId = zones.FirstOrDefault(zone => zone.StoreId == store.Id.ToString() && zone.IsActive)?.CityId;
        var city = cityId is null ? cities.FirstOrDefault(item => item.Name.Equals(store.City, StringComparison.OrdinalIgnoreCase)) : cities.FirstOrDefault(item => item.Id == cityId);
        try { return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(city?.TimeZoneId ?? "Asia/Kolkata")).DateTime); }
        catch (TimeZoneNotFoundException) { return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.Local).DateTime); }
        catch (InvalidTimeZoneException) { return TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.Local).DateTime); }
    }
    private static bool IsWithinStoreHours(StoreBranch store, TimeOnly now) => store.OpensAt <= store.ClosesAt ? now >= store.OpensAt && now <= store.ClosesAt : now >= store.OpensAt || now <= store.ClosesAt;
    private static StoreBranch? FindLocalStoreAddressMatch(string address, IEnumerable<StoreBranch> stores)
    {
        var addressTokens = System.Text.RegularExpressions.Regex.Matches(address, @"[\p{L}\p{N}]{5,}")
            .Select(match => match.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var genericRoadTerms = new HashSet<string>(["main", "road", "street", "avenue", "highway", "market", "branch", "store"], StringComparer.OrdinalIgnoreCase);
        return stores.FirstOrDefault(store => System.Text.RegularExpressions.Regex.Matches(store.Address, @"[\p{L}\p{N}]{5,}")
            .Select(match => match.Value).Any(token => !genericRoadTerms.Contains(token) && addressTokens.Contains(token)));
    }
    private static double DistanceKm(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        const double earthRadius = 6371;
        var dLat = (latitude2 - latitude1) * Math.PI / 180;
        var dLon = (longitude2 - longitude1) * Math.PI / 180;
        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(latitude1 * Math.PI / 180) * Math.Cos(latitude2 * Math.PI / 180) * Math.Pow(Math.Sin(dLon / 2), 2);
        return earthRadius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
    private static bool CanManage(ClaimsPrincipal user) => IsAdmin(user) || (user.IsInRole("Manager") && Guid.TryParse(user.FindFirstValue("store_id"), out _));
    private static bool ManagerStoreMatches(ClaimsPrincipal user, string? storeId) => !user.IsInRole("Manager") || (!string.IsNullOrWhiteSpace(storeId) && string.Equals(user.FindFirstValue("store_id"), storeId, StringComparison.OrdinalIgnoreCase));
    private static bool TryCalculateSellingPrice(ManagedProductBody body, out decimal price, out string unit, out string error)
    {
        var units = new Dictionary<string, (string Dimension, decimal Factor)>(StringComparer.OrdinalIgnoreCase) { ["g"] = ("weight", 1), ["kg"] = ("weight", 1000), ["ml"] = ("volume", 1), ["l"] = ("volume", 1000), ["each"] = ("count", 1) };
        price = 0; unit = ""; error = "Price and selling units must use compatible units (g/kg, ml/l, or each).";
        if (!units.TryGetValue(body.PriceUnit, out var priceUnit) || !units.TryGetValue(body.SellingUnit, out var sellingUnit) || priceUnit.Dimension != sellingUnit.Dimension) return false;
        price = decimal.Round(body.Price * body.SellingQuantity * sellingUnit.Factor / (body.PriceQuantity * priceUnit.Factor), 2, MidpointRounding.AwayFromZero);
        unit = $"{body.SellingQuantity.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} {body.SellingUnit}";
        error = ""; return true;
    }
    private static async Task<IResult> ManagedProducts(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanManage(user)) return Results.Forbid();
        Guid? storeGuid = Guid.TryParse(storeId, out var parsedStore) ? parsedStore : null;
        var products = string.IsNullOrWhiteSpace(storeId)
            ? await db.Products.Join(db.Inventory, p => p.Id, i => i.ProductId, (p, i) => new { p.Id, p.Name, p.Category, p.Price, p.Unit, p.IsActive, i.Available, i.Reserved }).OrderBy(x => x.Category).ToListAsync(ct)
            : await db.Products.GroupJoin(db.StoreInventory.Where(i => i.StoreId == storeId), p => p.Id, i => i.ProductId, (p, items) => new { Product = p, Stock = items.FirstOrDefault() }).Select(x => new { x.Product.Id, x.Product.Name, x.Product.Category, x.Product.Price, x.Product.Unit, IsActive = x.Product.IsActive && !db.StoreProductAvailability.Any(a => a.ProductId == x.Product.Id && a.StoreId == storeId && !a.Available), Available = x.Stock == null ? 0 : x.Stock.Available, Reserved = x.Stock == null ? 0 : x.Stock.Reserved }).OrderBy(x => x.Category).ToListAsync(ct);
        var locations = storeGuid is null ? new Dictionary<Guid, ProductStoreLocation>() : await db.ProductStoreLocations.Where(x => x.StoreId == storeId).ToDictionaryAsync(x => x.ProductId, ct);
        return Results.Ok(products.Select(product => new { product.Id, product.Name, product.Category, product.Price, product.Unit, product.IsActive, product.Available, product.Reserved, Shelf = locations.GetValueOrDefault(product.Id)?.Shelf, Rack = locations.GetValueOrDefault(product.Id)?.Rack }));
    }
    private static async Task<IResult> ListProductCategories(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => CanManage(user) ? Results.Ok(await db.ProductCategories.Where(x => x.IsActive).OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> CreateProductCategory(ProductCategoryBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanManage(user)) return Results.Forbid();
        var name = body.Name?.Trim(); if (string.IsNullOrWhiteSpace(name)) return Results.BadRequest(new { error = "Category name is required." });
        if (body.ParentCategoryId is Guid parentId)
        {
            if (!await db.ProductCategories.AnyAsync(x => x.Id == parentId && x.IsActive, ct)) return Results.BadRequest(new { error = "Choose an existing parent category." });
            var depth = 1; var currentId = parentId;
            while (true) { var parent = await db.ProductCategories.Where(x => x.Id == currentId).Select(x => x.ParentCategoryId).SingleOrDefaultAsync(ct); if (parent is null) break; depth++; currentId = parent.Value; }
            if (depth >= 5) return Results.BadRequest(new { error = "Categories can be nested up to five levels." });
        }
        if (await db.ProductCategories.AnyAsync(x => x.ParentCategoryId == body.ParentCategoryId && x.Name.ToLower() == name.ToLower(), ct)) return Results.Conflict(new { error = "A category with this name already exists under that parent." });
        var category = new ProductCategory { Name = name, ParentCategoryId = body.ParentCategoryId, SortOrder = body.SortOrder };
        db.ProductCategories.Add(category); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/catalog/categories/{category.Id}", category);
    }
    private static async Task<IResult> CreateManagedProduct(ManagedProductBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user) || !ManagerStoreMatches(user, body.StoreId)) return Results.Forbid(); if (string.IsNullOrWhiteSpace(body.Name) || string.IsNullOrWhiteSpace(body.Category) || body.Price < 0 || body.PriceQuantity <= 0 || body.SellingQuantity <= 0 || body.Stock < 0) return Results.BadRequest(new { error = "Enter a name, category, valid base price and selling quantity, and non-negative stock." }); if (!await db.ProductCategories.AnyAsync(x => x.Name == body.Category && x.IsActive, ct)) return Results.BadRequest(new { error = "Choose an active category." }); if (!TryCalculateSellingPrice(body, out var sellingPrice, out var unit, out var error)) return Results.BadRequest(new { error }); var p = new Product { Name = body.Name.Trim(), Category = body.Category.Trim(), Price = sellingPrice, Unit = unit, IsActive = body.IsActive }; db.Products.Add(p); db.Inventory.Add(new InventoryItem { ProductId = p.Id, Available = body.Stock }); if (!string.IsNullOrWhiteSpace(body.StoreId)) db.StoreInventory.Add(new StoreInventoryItem { ProductId = p.Id, StoreId = body.StoreId, Available = body.Stock }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Catalog product created", Resource = $"Product:{p.Id};Store:{body.StoreId};OpeningStock:{body.Stock}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/catalog/products/{p.Id}", p); }
    private static async Task<IResult> UpdateManagedProduct(Guid id, ManagedProductBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var p = await db.Products.FindAsync([id], ct); if (p is null) return Results.NotFound(); if (string.IsNullOrWhiteSpace(body.Name) || string.IsNullOrWhiteSpace(body.Category) || body.Price < 0 || body.PriceQuantity <= 0 || body.SellingQuantity <= 0 || body.Stock < 0) return Results.BadRequest(new { error = "Enter a name, category, valid base price and selling quantity, and non-negative stock." }); if (!await db.ProductCategories.AnyAsync(x => x.Name == body.Category && x.IsActive, ct)) return Results.BadRequest(new { error = "Choose an active category." }); if (!TryCalculateSellingPrice(body, out var price, out var unit, out var error)) return Results.BadRequest(new { error }); p.Name = body.Name.Trim(); p.Category = body.Category.Trim(); p.Price = price; p.Unit = unit; p.IsActive = body.IsActive; var i = await db.Inventory.FindAsync([id], ct); if (i is not null) i.Available = body.Stock; await db.SaveChangesAsync(ct); return Results.Ok(p); }
    private static async Task<IResult> DeleteManagedProduct(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var p = await db.Products.FindAsync([id], ct); if (p is null) return Results.NotFound(); p.IsActive = false; await db.SaveChangesAsync(ct); return Results.NoContent(); }
    private static async Task<IResult> UpdateManagedStock(Guid id, StockBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanManage(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(body.StoreId) || string.IsNullOrWhiteSpace(body.Reason))
            return Results.BadRequest(new { error = "A store and adjustment reason are required." });
        if (!ManagerStoreMatches(user, body.StoreId)) return Results.Forbid();
        if (!await db.Products.AnyAsync(product => product.Id == id, ct) ||
            !await db.Stores.AnyAsync(store => store.Id.ToString() == body.StoreId, ct))
            return Results.NotFound();

        var stock = await db.StoreInventory.FindAsync([id, body.StoreId], ct);
        if (stock is null)
        {
            stock = new StoreInventoryItem { ProductId = id, StoreId = body.StoreId };
            db.StoreInventory.Add(stock);
        }
        if (body.Available < stock.Reserved) return Results.BadRequest(new { error = "Available stock cannot be lower than reserved stock." });

        var delta = body.Available - stock.Available;
        stock.Available = body.Available;
        stock.Version++;
        if (delta != 0)
        {
            db.StockMovements.Add(new StockMovement { ProductId = id, StoreId = body.StoreId, Type = "Adjustment", QuantityDelta = delta, Reason = body.Reason.Trim(), ActorId = Actor(user) });
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Stock adjusted by {delta}: {body.Reason.Trim()}", Resource = $"Product:{id};Store:{body.StoreId}" });
        }
        await db.SaveChangesAsync(ct);
        return Results.Ok(stock);
    }
    private static async Task<IResult> CreateStore(StoreBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user)) return Results.Forbid(); if (!ValidCoordinates(body.Latitude, body.Longitude)) return Results.BadRequest(new { error = "Enter a valid store latitude and longitude." }); var x = new StoreBranch { Name = body.Name, Address = body.Address, Latitude = body.Latitude, Longitude = body.Longitude, OpensAt = body.OpensAt, ClosesAt = body.ClosesAt, IsOpen = body.IsOpen ?? true, DeliveryRadiusKm = body.DeliveryRadiusKm }; db.Stores.Add(x); foreach (var productId in await db.Products.Select(p => p.Id).ToListAsync(ct)) db.StoreInventory.Add(new StoreInventoryItem { ProductId = productId, StoreId = x.Id.ToString(), Available = 0 }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store branch created", Resource = $"Store:{x.Id}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/stores/{x.Id}", x); }
    private static async Task<IResult> UpdateStore(Guid id, StoreBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if ((!IsAdmin(user) && !user.IsInRole("Manager")) || (user.IsInRole("Manager") && !ManagerStoreMatches(user, id.ToString()))) return Results.Forbid(); if (!ValidCoordinates(body.Latitude, body.Longitude)) return Results.BadRequest(new { error = "Enter a valid store latitude and longitude." }); var x = await db.Stores.FindAsync([id], ct); if (x is null) return Results.NotFound(); x.Name = body.Name; x.Address = body.Address; x.Latitude = body.Latitude; x.Longitude = body.Longitude; x.OpensAt = body.OpensAt; x.ClosesAt = body.ClosesAt; if (body.IsOpen.HasValue) x.IsOpen = body.IsOpen.Value; x.DeliveryRadiusKm = body.DeliveryRadiusKm; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store hours, availability, or service area updated", Resource = $"Store:{id};Open:{x.OpensAt};Close:{x.ClosesAt};IsOpen:{x.IsOpen}" }); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> CreateSupplier(SupplierBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var x = new Supplier { Name = body.Name, Contact = body.Contact }; db.Suppliers.Add(x); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Supplier created", Resource = $"Supplier:{x.Id};Name:{x.Name}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/suppliers/{x.Id}", x); }
    private static async Task<IResult> ListSuppliers(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.Suppliers.OrderBy(x => x.Name).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> CreatePurchaseOrder(PurchaseOrderBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var x = new Domain.PurchaseOrder { SupplierId = body.SupplierId, StoreId = body.StoreId, Lines = body.Lines.Select(l => new PurchaseOrderLine { ProductId = l.ProductId, Quantity = l.Quantity }).ToList() }; db.PurchaseOrders.Add(x); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Purchase order created", Resource = $"PurchaseOrder:{x.Id};Store:{x.StoreId};Supplier:{x.SupplierId}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/purchase-orders/{x.Id}", x); }
    private static async Task<IResult> ListPurchaseOrders(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.PurchaseOrders.Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> ListTransfers(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) || user.IsInRole("Manager") ? Results.Ok(await db.StockTransfers.ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> CreateTransfer(TransferBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); if (body.Quantity < 1 || body.FromStoreId == body.ToStoreId || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.FromStoreId, ct) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.ToStoreId, ct) || !await db.Products.AnyAsync(x => x.Id == body.ProductId, ct)) return Results.BadRequest(new { error = "Choose an existing product, two different stores, and a positive quantity." }); var x = new StockTransfer { FromStoreId = body.FromStoreId, ToStoreId = body.ToStoreId, ProductId = body.ProductId, Quantity = body.Quantity, RequestedBy = Actor(user) }; db.StockTransfers.Add(x); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stock transfer requested", Resource = $"Transfer:{x.Id};From:{x.FromStoreId};To:{x.ToStoreId};Product:{x.ProductId};Quantity:{x.Quantity}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/stock-transfers/{x.Id}", x); }
    private static async Task<IResult> Audit(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) ? Results.Ok(await db.AuditEntries.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> LoginHistory(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => IsAdmin(user) ? Results.Ok(await db.LoginHistory.OrderByDescending(x => x.LoggedInAt).Take(500).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> Timeline(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var order = await db.Orders.FindAsync([id], ct); if (order is null) return Results.NotFound(); if (user.IsInRole("Customer") && order.CustomerId != Actor(user)) return Results.Forbid(); if (user.IsInRole("Rider") && order.RiderId != Actor(user)) return Results.Forbid(); if (user.IsInRole("Picker") && order.PickerId is not null && order.PickerId != Actor(user)) return Results.Forbid(); return Results.Ok(await db.OrderEvents.Where(x => x.OrderId == id).OrderBy(x => x.OccurredAt).ToListAsync(ct)); }
    private static async Task<IResult> AssignOrder(Guid id, AssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!IsAdmin(user) && !user.IsInRole("Manager")) return Results.Forbid(); var o = await db.Orders.FindAsync([id], ct); if (o is null) return Results.NotFound(); o.PickerId = body.PickerId ?? o.PickerId; o.RiderId = body.RiderId ?? o.RiderId; o.StoreId = body.StoreId ?? o.StoreId; o.IsPriority = body.IsPriority ?? o.IsPriority; o.DeliveryDeadline = body.DeliveryDeadline ?? o.DeliveryDeadline; db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = o.Status.ToString(), ActorId = Actor(user), Note = "Assignment updated" }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Order fulfillment assignment updated", Resource = $"Order:{id};Store:{o.StoreId};Picker:{o.PickerId};Rider:{o.RiderId}" }); await db.SaveChangesAsync(ct); return Results.Ok(o); }
    private static async Task<IResult> Dashboard(string? storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var orders = string.IsNullOrWhiteSpace(storeId) ? db.Orders.AsQueryable() : db.Orders.Where(x => x.StoreId == storeId); var pending = await orders.CountAsync(x => x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct); var delayed = await orders.CountAsync(x => x.DeliveryDeadline != null && x.DeliveryDeadline < DateTimeOffset.UtcNow && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct); var activeRiders = await db.Riders.CountAsync(r => r.IsOnline && (string.IsNullOrWhiteSpace(storeId) || r.StoreId == storeId), ct); return Results.Ok(new { totalOrders = await orders.CountAsync(ct), activePickers = await db.StaffAssignments.CountAsync(x => x.Role == "Picker" && x.Active && (storeId == null || x.StoreId == storeId), ct), activeRiders, pendingOrders = pending, delayedOrders = delayed, revenue = await orders.Where(x => x.PaymentCompleted || x.PaymentMethod == "COD").SumAsync(x => (decimal?)x.Total, ct) ?? 0, cancellations = await orders.CountAsync(x => x.Status == OrderStatus.Cancelled, ct) }); }
    private static async Task<IResult> Notifications(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => Results.Ok(await db.Notifications.Where(x => x.UserId == null || x.UserId == Actor(user)).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct));
    private static async Task<IResult> Broadcast(BroadcastBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var n = new Notification { Title = body.Title, Message = body.Message, Type = "Broadcast" }; db.Notifications.Add(n); await db.SaveChangesAsync(ct); return Results.Ok(n); }
    private static async Task<IResult> MarkRead(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var n = await db.Notifications.FindAsync([id], ct); if (n is null || (n.UserId != null && n.UserId != Actor(user))) return Results.NotFound(); n.Read = true; await db.SaveChangesAsync(ct); return Results.Ok(n); }
    private static async Task<IResult> AssignStaff(StaffAssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var a = new StaffAssignment { StaffId = body.StaffId, Role = body.Role, StoreId = body.StoreId }; db.StaffAssignments.Add(a); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/staff/assignments/{a.Id}", a); }
    private static async Task<IResult> StaffAssignments(MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) => CanManage(user) ? Results.Ok(await db.StaffAssignments.Where(x => x.Active).ToListAsync(ct)) : Results.Forbid();
    private static async Task<IResult> RequestLeave(LeaveBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var x = new LeaveRequest { StaffId = Actor(user), From = body.From, To = body.To, Reason = body.Reason }; db.LeaveRequests.Add(x); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/features/staff/leave/{x.Id}", x); }
    private static async Task<IResult> ReviewLeave(Guid id, ReviewBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); var x = await db.LeaveRequests.FindAsync([id], ct); if (x is null) return Results.NotFound(); x.Status = body.Approved ? ReviewStatus.Approved : ReviewStatus.Rejected; x.ReviewedBy = Actor(user); await db.SaveChangesAsync(ct); return Results.Ok(x); }
    private static async Task<IResult> Performance(string staffId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (Actor(user) != staffId && !CanManage(user)) return Results.Forbid();
        var completedQuery = db.Orders.Where(x => x.PickerId == staffId && (x.Status == OrderStatus.Picked || x.Status == OrderStatus.Packed || x.Status == OrderStatus.ReadyForPickup || x.Status == OrderStatus.Assigned || x.Status == OrderStatus.Accepted || x.Status == OrderStatus.ArrivedAtStore || x.Status == OrderStatus.OutForDelivery || x.Status == OrderStatus.Delivered));
        var ordersCompleted = await completedQuery.CountAsync(ct);
        var completed = await completedQuery.Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct);
        var ids = completed.Select(x => x.Id).ToList();
        var events = await db.OrderEvents.Where(x => ids.Contains(x.OrderId) && (x.Status == nameof(OrderStatus.Picking) || x.Status == nameof(OrderStatus.Picked))).OrderBy(x => x.OccurredAt).ToListAsync(ct);
        var history = completed.Select(order => {
            var started = events.FirstOrDefault(x => x.OrderId == order.Id && x.Status == nameof(OrderStatus.Picking));
            var finished = events.FirstOrDefault(x => x.OrderId == order.Id && x.Status == nameof(OrderStatus.Picked));
            var requested = order.Lines.Sum(x => x.Quantity);
            var picked = order.Lines.Sum(x => Math.Min(x.PickedQuantity, x.Quantity));
            return new { orderId = order.Id, completedAt = finished?.OccurredAt ?? order.CreatedAt, itemsRequested = requested, itemsPicked = picked, accuracyPercent = requested == 0 ? 100 : Math.Round((decimal)picked * 100 / requested, 1), durationMinutes = started is not null && finished is not null ? Math.Max(0, (finished.OccurredAt - started.OccurredAt).TotalMinutes) : (double?)null };
        }).ToList();
        var pickedTotal = history.Sum(x => x.itemsPicked);
        var requestedTotal = history.Sum(x => x.itemsRequested);
        var durations = history.Where(x => x.durationMinutes.HasValue).Select(x => x.durationMinutes!.Value).ToArray();
        var incentives = await db.PickerIncentives.Where(x => x.PickerId == staffId).OrderByDescending(x => x.Period).Take(12).ToListAsync(ct);
        var currentPeriod = new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var currentIncentive = incentives.FirstOrDefault(x => x.Period == currentPeriod);
        return Results.Ok(new { ordersCompleted, activeOrders = await db.Orders.CountAsync(x => x.PickerId == staffId && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct), itemsMissed = Math.Max(0, requestedTotal - pickedTotal), accuracyPercent = requestedTotal == 0 ? 100 : Math.Round((decimal)pickedTotal * 100 / requestedTotal, 1), averageMinutes = durations.Length == 0 ? 0 : Math.Round(durations.Average(), 1), currentMonthIncentive = currentIncentive?.Amount, currentMonthIncentiveNote = currentIncentive?.Note, incentives, history });
    }
    private static async Task<IResult> PickerIncentives(string staffId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!user.IsInRole("Picker") && !CanManage(user)) return Results.Forbid();
        if (user.IsInRole("Picker") && Actor(user) != staffId) return Results.Forbid();
        return Results.Ok(await db.PickerIncentives.Where(x => x.PickerId == staffId).OrderByDescending(x => x.Period).Take(24).ToListAsync(ct));
    }
    private static async Task<IResult> SavePickerIncentive(string staffId, PickerIncentiveBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanManage(user)) return Results.Forbid();
        if (body.Amount < 0 || body.Amount > 9_999_999_999.99m) return Results.BadRequest(new { error = "Enter a non-negative incentive amount within the supported range." });
        if (!await db.StaffAssignments.AnyAsync(x => x.StaffId == staffId && x.Role == "Picker", ct) &&
            !await db.StaffShifts.AnyAsync(x => x.StaffId == staffId && x.Role == "Picker", ct) &&
            !await db.Orders.AnyAsync(x => x.PickerId == staffId, ct)) return Results.NotFound(new { error = "Picker was not found." });
        var period = new DateOnly(body.Period.Year, body.Period.Month, 1);
        var incentive = await db.PickerIncentives.SingleOrDefaultAsync(x => x.PickerId == staffId && x.Period == period, ct);
        if (incentive is null)
        {
            incentive = new PickerIncentive { PickerId = staffId, Period = period, Amount = body.Amount, Note = body.Note?.Trim(), ConfiguredBy = Actor(user) };
            db.PickerIncentives.Add(incentive);
        }
        else
        {
            incentive.Amount = body.Amount; incentive.Note = body.Note?.Trim(); incentive.ConfiguredBy = Actor(user); incentive.ConfiguredAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        return Results.Ok(incentive);
    }
    private static async Task<IResult> Export(string kind, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { if (!CanManage(user)) return Results.Forbid(); object data = kind.ToLowerInvariant() switch { "orders" => await db.Orders.AsNoTracking().ToListAsync(ct), "audit" => await db.AuditEntries.AsNoTracking().ToListAsync(ct), "refunds" => await db.Refunds.AsNoTracking().ToListAsync(ct), "reports" => new { orders = await db.Orders.CountAsync(ct), sales = await db.Orders.SumAsync(x => (decimal?)x.Total, ct) ?? 0 }, _ => new { error = "Unknown export type" } }; return Results.Ok(data); }
}

public sealed record PickRequest(string Barcode, int Quantity);
public sealed record OutOfStockBody(Guid OrderLineId, int MissingQuantity, string? Note = null);
public sealed record StoreLocationBody(string StoreId, string Shelf, string Rack);
public sealed record ReplacementRequestBody(Guid OrderLineId, Guid ReplacementProductId, string Reason);
public sealed record ReviewBody(bool Approved);
public sealed record ComplaintStatusBody(string Status);
public sealed record ProofBody(string? PhotoData, string? Otp);
public sealed record LocationBody(decimal Latitude, decimal Longitude);
public sealed record KycBody(string Type, string DocumentReference, string? Name = null, string? Vehicle = null);
public sealed record AvailabilityBody(bool Online);
public sealed record StatusBody(bool Suspended);
public sealed record PickerShiftBody(bool Online, string StoreId);
public sealed record ComplaintBody(Guid OrderId, string Type, string Description);
public sealed record RefundBody(Guid OrderId, Guid? ComplaintId, decimal Amount);
public sealed record ShiftBody(string StaffId, string Role, string StoreId, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
public sealed record GigBody(string Title, string Area, DateTimeOffset StartsAt, DateTimeOffset EndsAt, decimal MinimumHourlyPay, decimal MaximumHourlyPay, decimal? Incentive = null, decimal? ExtraCharge = null, string? Note = null);
public sealed record AttendanceBody(AttendanceStatus Status);
public sealed record SettlementBody(string RiderId, decimal ExpectedAmount, decimal CollectedAmount, string? StoreId = null);
public sealed record CouponBody(string Code, decimal Amount, decimal MinimumOrderValue, DateTimeOffset ExpiresAt, DateTimeOffset StartsAt = default, int? MaxRedemptions = null, int MaxPerCustomer = 1, bool NewCustomersOnly = false, string? Campaign = null);
public sealed record CouponValidationBody(string Code, decimal Subtotal);
public sealed record WalletTopupBody(decimal Amount);
public sealed record ReferralClaimBody(string Code);
public sealed record CheckoutRuleBody(decimal DeliveryCharge, decimal HandlingCharge, decimal FreeDeliveryMinimum, int MinimumScheduleMinutes, int MaximumScheduleDays, int ScheduleIntervalMinutes, decimal ReferralWalletCredit = 0);
public sealed record RedeemBody(int Points);
public sealed record PushBody(string Endpoint, string? Platform);
public sealed record QualityBody(bool FreshnessPassed, bool DamageFree, decimal? ConfirmedWeight, string? PhotoData, bool PackingComplete);
public sealed record HandoverBody(string RiderId, string? SignatureData, string? PickupOtp);
public sealed record PackageBody(string Id, string Label, List<Guid> ItemIds);
public sealed record PackagesBody(List<PackageBody> Packages);
public sealed record RiderIssueBody(Guid? OrderId, string Type, string Description);
public sealed record RatingBody(Guid OrderId, string RiderId, int Score, string? Feedback);
public sealed record AddressBody(string Label, string Address, bool IsDefault, decimal? Latitude = null, decimal? Longitude = null, string? ReceiverName = null, string? ReceiverPhone = null);
public sealed record GuidProductBody(Guid ProductId);
public sealed record ReviewProductBody(Guid ProductId, Guid OrderId, int Score, string? Comment);
public sealed record SubscriptionBody(string ProductName, int Quantity, string Frequency, DateTimeOffset NextDelivery);
public sealed record SupportBody(Guid? OrderId, string Message);
public sealed record PaymentBody(Guid OrderId, string Method, decimal Amount);
public sealed record StripeCheckoutBody(Guid OrderId);
public sealed record StripeCompleteBody(Guid OrderId, string CheckoutSessionId);
public sealed record PreferenceBody(string Language, bool DarkMode, bool PushEnabled);
public sealed record StoreBody(string Name, string Address, decimal Latitude, decimal Longitude, TimeOnly OpensAt, TimeOnly ClosesAt, decimal DeliveryRadiusKm, bool? IsOpen = null);
public sealed record SupplierBody(string Name, string Contact);
public sealed record PurchaseOrderBody(Guid SupplierId, string StoreId, List<PurchaseOrderLineBody> Lines);
public sealed record PurchaseOrderLineBody(Guid ProductId, int Quantity);
public sealed record TransferBody(string FromStoreId, string ToStoreId, Guid ProductId, int Quantity);
public sealed record ManagedProductBody(string Name, string Category, decimal Price, int Stock, bool IsActive, decimal PriceQuantity = 1, string PriceUnit = "each", decimal SellingQuantity = 1, string SellingUnit = "each", string? StoreId = null);
public sealed record ProductCategoryBody(string Name, Guid? ParentCategoryId = null, int SortOrder = 0);
public sealed record StockBody(int Available, string StoreId, string Reason);
public sealed record AssignmentBody(string? PickerId, string? RiderId, string? StoreId, bool? IsPriority, DateTimeOffset? DeliveryDeadline);
public sealed record BroadcastBody(string Title, string Message);
public sealed record StaffAssignmentBody(string StaffId, string Role, string StoreId);
public sealed record LeaveBody(DateOnly From, DateOnly To, string Reason);
public sealed record PickerIncentiveBody(DateOnly Period, decimal Amount, string? Note = null);
public sealed record RiderAssignmentBody(string ZoneId);
public sealed record RiderIssueResolutionBody(string Resolution);
public sealed record RiderPayoutOnboardingBody(string? Email);

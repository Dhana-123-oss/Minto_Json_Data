using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;
using Minto.Api.Identity;
using Minto.Domain.Geography;

namespace Minto.Api.Features;

public static class CentralAdminEndpoints
{
    public static IEndpointRouteBuilder MapCentralAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapStripeWebhook();
        var g = app.MapGroup("/api/v1/admin/central").WithTags("Central Admin").RequireAuthorization("Admin");
        g.MapGet("/campaigns", ListCampaigns);
        g.MapGet("/rider-offers", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.RiderOffers.OrderByDescending(x => x.StartsAt).ToListAsync(ct)));
        g.MapPost("/rider-offers", SaveRiderOffer);
        g.MapPut("/rider-offers/{id:guid}", UpdateRiderOffer);
        g.MapDelete("/rider-offers/{id:guid}", DeleteRiderOffer);
        g.MapGet("/permission-catalog", () => Results.Ok(PermissionCatalog));
        g.MapGet("/cities", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Cities.OrderBy(x => x.Name).ToListAsync(ct)));
        g.MapPost("/cities", SaveCity);
        g.MapPut("/cities/{id:guid}", UpdateCity);
        g.MapDelete("/cities/{id:guid}", DeleteCity);
        g.MapGet("/zones", async (Guid? cityId, MintoDbContext db, CancellationToken ct) => { var q = db.ServiceZones.AsQueryable(); if (cityId.HasValue) q = q.Where(x => x.CityId == cityId.Value); return Results.Ok(await q.OrderBy(x => x.Name).ToListAsync(ct)); });
        g.MapGet("/zones/{id:guid}", async (Guid id, MintoDbContext db, CancellationToken ct) => await db.ServiceZones.FindAsync([id], ct) is { } zone ? Results.Ok(zone) : Results.NotFound());
        g.MapPost("/zones", SaveServiceZone);
        g.MapPut("/zones/{id:guid}", UpdateServiceZone);
        g.MapDelete("/zones/{id:guid}", DeleteServiceZone);
        g.MapGet("/zones/{id:guid}/contains", CheckServiceZone);
        g.MapGet("/skus", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Products.OrderBy(x => x.SkuCode).ThenBy(x => x.Name).Select(x => new { productId = x.Id, x.SkuCode, x.Name, x.Category, x.Unit, x.Price, x.IsActive }).ToListAsync(ct)));
        g.MapPut("/skus/{productId:guid}", SaveSku);
        g.MapPost("/campaigns", SaveCampaign);
        g.MapPut("/campaigns/{id:guid}", UpdateCampaign);
        g.MapDelete("/campaigns/{id:guid}", DeleteCampaign);
        g.MapGet("/payouts", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.AdminPayouts.OrderByDescending(x => x.CreatedAt).ToListAsync(ct)));
        g.MapGet("/payout-accounts", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.StripeConnectedAccounts.OrderBy(x => x.PayeeType).ThenBy(x => x.PayeeId).ToListAsync(ct)));
        g.MapPost("/payout-accounts/onboard", StartPayoutAccountOnboarding);
        g.MapGet("/payments", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Payments.OrderByDescending(x => x.Id).Take(500).ToListAsync(ct)));
        g.MapGet("/reconciliation", ReconciliationReport);
        g.MapPost("/reconciliation/{sourceType}/{sourceId}", ReconcileFinancialRecord);
        g.MapPost("/payments/{orderId:guid}/link-stripe-session", LinkStripeSession);
        g.MapPost("/payouts", CreatePayout);
        g.MapPost("/payouts/{id:guid}/execute", ExecutePayout);
        g.MapGet("/role-permissions", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.RolePermissionGrants.OrderBy(x => x.Role).ThenBy(x => x.Permission).ToListAsync(ct)));
        g.MapPut("/role-permissions", SaveRolePermission);
        g.MapGet("/analytics", AdminAnalytics);
        g.MapGet("/stores/dark", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Stores.Where(x => x.IsDarkStore).OrderBy(x => x.Name).ToListAsync(ct)));
        g.MapPut("/stores/{id:guid}/operations", UpdateStoreOperations);
        g.MapPut("/stores/{id:guid}/dark-operations", UpdateDarkStoreOperations);
        g.MapGet("/geography", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Stores.OrderBy(x => x.City).ThenBy(x => x.Zone).Select(x => new { x.Id, x.Name, x.City, x.Zone, x.Latitude, x.Longitude, x.DeliveryRadiusKm, x.IsDarkStore }).ToListAsync(ct)));
        g.MapGet("/cancellations", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Orders
            .Where(x => x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled && x.Status != OrderStatus.OutForDelivery)
            .OrderByDescending(x => x.CreatedAt).Select(x => new { x.Id, x.CustomerId, x.StoreId, x.Status, x.Total, x.PaymentMethod, x.PaymentCompleted, x.CreatedAt, x.CancellationReason, lineCount = x.Lines.Count }).ToListAsync(ct)));
        g.MapPost("/cancellations/{id:guid}", CancelOrder);
        g.MapGet("/products/{productId:guid}/images", async (Guid productId, MintoDbContext db, CancellationToken ct) => Results.Ok(await db.ProductImages.Where(x => x.ProductId == productId).OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt).ToListAsync(ct)));
        g.MapPost("/products/{productId:guid}/images/upload", UploadProductImage);
        g.MapPost("/products/{productId:guid}/images", AddProductImage);
        g.MapPut("/product-images/{id:guid}", UpdateProductImage);
        g.MapDelete("/product-images/{id:guid}", DeleteProductImage);
        g.MapGet("/banners", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.MarketingBanners.OrderByDescending(x => x.CreatedAt).ToListAsync(ct)));
        g.MapGet("/public/banners", async (string? placement, MintoDbContext db, CancellationToken ct) =>
        {
            var now = DateTimeOffset.UtcNow;
            return Results.Ok(await db.MarketingBanners.Where(x => x.IsActive && x.StartsAt <= now && x.EndsAt > now && (placement == null || x.Placement == placement)).OrderBy(x => x.Placement).ThenByDescending(x => x.StartsAt).ToListAsync(ct));
        }).AllowAnonymous();
        g.MapPost("/banners", CreateBanner);
        g.MapPut("/banners/{id:guid}", UpdateBanner);
        g.MapDelete("/banners/{id:guid}", DeleteBanner);
        g.MapGet("/customers", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.CustomerAccounts.OrderBy(x => x.FullName).ToListAsync(ct)));
        g.MapPost("/customers/{id}/status", async (string id, CustomerStatusBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var customer = await db.CustomerAccounts.FindAsync([id], ct); if (customer is null) return Results.NotFound();
            customer.Active = body.Active; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = body.Active ? "Customer restored" : "Customer suspended", Resource = $"Customer:{id}" });
            await db.SaveChangesAsync(ct); return Results.Ok(customer);
        });
        g.MapGet("/staff", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.StaffMembers.OrderBy(x => x.Role).ThenBy(x => x.Name).Select(x => new { x.Id, staffId = x.UserId, x.Name, x.Email, x.Role, x.StoreId, x.Active }).ToListAsync(ct)));
        g.MapPost("/staff/pickers", CreatePicker);
        g.MapPost("/staff/managers", CreateStoreManager);
        g.MapPut("/staff/{id:guid}/active", SetStaffActive);
        g.MapPut("/staff/{id:guid}/assignment", UpdateStaffAssignment);
        g.MapGet("/customers/{id}/workspace", CustomerWorkspace);
        g.MapGet("/wallets", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.CustomerAccounts.OrderBy(x => x.FullName).Select(c => new { customerId = c.Id, customerName = c.FullName, email = c.Email, phone = c.Phone, balance = db.CustomerWallets.Where(w => w.CustomerId == c.Id).Select(w => (decimal?)w.Balance).FirstOrDefault() ?? 0m, entries = db.WalletEntries.Count(e => e.CustomerId == c.Id) }).ToListAsync(ct)));
        g.MapGet("/wallets/{customerId}/entries", async (string customerId, MintoDbContext db, CancellationToken ct) =>
        {
            if (!await db.CustomerAccounts.AnyAsync(x => x.Id == customerId, ct)) return Results.NotFound();
            return Results.Ok(await db.WalletEntries.Where(x => x.CustomerId == customerId).OrderByDescending(x => x.CreatedAt).Take(200).ToListAsync(ct));
        });
        g.MapPost("/wallets/{customerId}/adjustments", AdjustWallet);
        g.MapGet("/referrals", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Referrals.OrderByDescending(x => x.Id).ToListAsync(ct)));
        g.MapPost("/referrals/{id:guid}/status", async (Guid id, ReferralStatusBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var referral = await db.Referrals.FindAsync([id], ct); if (referral is null) return Results.NotFound();
            if (referral.ReferredCustomerId is not null) return Results.BadRequest(new { error = "Only a referral code can be activated or disabled; claims use the review action." });
            referral.Status = body.Active ? "Active" : "Disabled";
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = body.Active ? "Referral code activated" : "Referral code disabled", Resource = $"Referral:{id};Code:{referral.Code}" });
            await db.SaveChangesAsync(ct); return Results.Ok(referral);
        });
        g.MapPost("/referrals/{id:guid}/reject", RejectReferral);
        g.MapGet("/notifications", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.Notifications.OrderByDescending(x => x.CreatedAt).Take(500).ToListAsync(ct)));
        g.MapPost("/notifications/broadcast", async (BroadcastBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(body.Title) || string.IsNullOrWhiteSpace(body.Message)) return Results.BadRequest(new { error = "Title and message are required." });
            var item = new Notification { Title = body.Title.Trim(), Message = body.Message.Trim(), Type = "Broadcast" }; db.Notifications.Add(item);
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Admin notification broadcast created", Resource = $"Notification:{item.Id}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/notifications/{item.Id}", item);
        });
        g.MapGet("/pricing", async (string? storeId, MintoDbContext db, CancellationToken ct) =>
        {
            var products = await db.Products.OrderBy(x => x.Name).ToListAsync(ct);
            var stores = await db.Stores.OrderBy(x => x.Name).ToListAsync(ct);
            var overrides = await db.StoreProductPrices.ToListAsync(ct);
            var selectedStores = stores.Where(s => storeId == null || s.Id.ToString() == storeId).ToList();
            return Results.Ok(products.SelectMany(p => selectedStores.Select(s =>
            {
                var o = overrides.FirstOrDefault(x => x.ProductId == p.Id && x.StoreId == s.Id.ToString());
                return new { productId = p.Id, productName = p.Name, globalPrice = p.Price, storeId = s.Id.ToString(), storeName = s.Name, overridePrice = o?.Price, reason = o?.Reason, updatedAt = o?.UpdatedAt };
            })));
        });
        g.MapPut("/pricing/{productId:guid}", async (Guid productId, PriceBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (body.Price <= 0 || string.IsNullOrWhiteSpace(body.Reason)) return Results.BadRequest(new { error = "Enter a positive price and reason." });
            if (!await db.Products.AnyAsync(x => x.Id == productId, ct) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct)) return Results.NotFound();
            var item = await db.StoreProductPrices.FindAsync([productId, body.StoreId], ct);
            if (item is null) { item = new StoreProductPrice { ProductId = productId, StoreId = body.StoreId, Price = body.Price, Reason = body.Reason.Trim(), AuthorizedBy = Actor(user) }; db.StoreProductPrices.Add(item); }
            else { item.Price = body.Price; item.Reason = body.Reason.Trim(); item.AuthorizedBy = Actor(user); item.UpdatedAt = DateTimeOffset.UtcNow; }
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Central Admin store price updated", Resource = $"Product:{productId};Store:{body.StoreId};Price:{body.Price}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
        });
        g.MapPut("/pricing/global/{productId:guid}", UpdateGlobalPrice);
        g.MapDelete("/pricing/{productId:guid}/{storeId}", DeleteStorePrice);
        g.MapGet("/checkout-rules", async (MintoDbContext db, CancellationToken ct) => Results.Ok(await db.CheckoutRules.OrderBy(x => x.Id).FirstOrDefaultAsync(ct) ?? new CheckoutRule()));
        g.MapPut("/checkout-rules", async (CheckoutRule body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            if (body.DeliveryCharge < 0 || body.HandlingCharge < 0 || body.FreeDeliveryMinimum < 0 || body.ReferralWalletCredit < 0 || body.RiderRatePerKm < 0 || body.MinimumScheduleMinutes < 0 || body.MaximumScheduleDays < 1 || body.ScheduleIntervalMinutes < 1) return Results.BadRequest(new { error = "Configuration values must be non-negative and schedule ranges valid." });
            body.Id = 1; db.CheckoutRules.Update(body); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Checkout configuration updated", Resource = "CheckoutRule:1" }); await db.SaveChangesAsync(ct); return Results.Ok(body);
        });
        return app;
    }
    static async Task<IResult> SaveCampaign(CampaignBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!ValidCampaign(body)) return Results.BadRequest(new { error = "Provide a campaign name, a valid date range, a supported audience, a non-negative optional budget, and an existing coupon code when supplied." });
        if (!string.IsNullOrWhiteSpace(body.CouponCode) && !await db.Coupons.AnyAsync(x => x.Code == body.CouponCode.Trim().ToUpperInvariant(), ct)) return Results.BadRequest(new { error = "The selected coupon code does not exist." });
        var couponCode = string.IsNullOrWhiteSpace(body.CouponCode) ? null : body.CouponCode.Trim().ToUpperInvariant();
        if (couponCode is not null && await db.AdminCampaigns.AnyAsync(x => x.CouponCode == couponCode, ct)) return Results.Conflict(new { error = "That coupon is already linked to another campaign." });
        var item = new AdminCampaign { Name = body.Name.Trim(), Description = body.Description?.Trim(), CouponCode = couponCode, Audience = body.Audience?.Trim() ?? "All", Budget = body.Budget, StartsAt = body.StartsAt, EndsAt = body.EndsAt, IsActive = body.IsActive };
        db.AdminCampaigns.Add(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Campaign created", Resource = $"Campaign:{item.Id}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/campaigns/{item.Id}", item);
    }
    static async Task<IResult> SaveSku(Guid productId, SkuBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([productId], ct); if (product is null) return Results.NotFound();
        var sku = body.SkuCode?.Trim().ToUpperInvariant(); if (!string.IsNullOrWhiteSpace(sku) && (sku.Length > 64 || !System.Text.RegularExpressions.Regex.IsMatch(sku, "^[A-Z0-9][A-Z0-9._-]*$"))) return Results.BadRequest(new { error = "SKU codes must use up to 64 letters, numbers, dots, underscores, or hyphens." });
        if (sku is not null && await db.Products.AnyAsync(x => x.Id != productId && x.SkuCode == sku, ct)) return Results.Conflict(new { error = "That SKU code is already assigned." });
        product.SkuCode = string.IsNullOrWhiteSpace(sku) ? null : sku; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Global SKU updated", Resource = $"Product:{productId};SKU:{product.SkuCode}" }); await db.SaveChangesAsync(ct); return Results.Ok(new { product.Id, product.SkuCode, product.Name });
    }
    static async Task<IResult> CreateStoreManager(ManagerBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var name = body.Name?.Trim(); var email = body.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(name) || name.Length is < 2 or > 100 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || string.IsNullOrWhiteSpace(body.StoreId) || !Guid.TryParse(body.StoreId, out _) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || string.IsNullOrWhiteSpace(body.Password) || body.Password.Length < 12) return Results.BadRequest(new { error = "Enter a valid name, work email, store, and password of at least 12 characters." });
        if (await db.IdentityAccounts.AnyAsync(x => x.Email == email, ct)) return Results.Conflict(new { error = "An account with this email already exists." });
        var account = new IdentityAccount { Name = name, Email = email!, PasswordHash = PasswordHashing.Hash(body.Password), Role = "Manager", StoreId = body.StoreId };
        var staff = new StaffMember { UserId = account.Id, Name = name, Email = email!, Role = "Supervisor", StoreId = body.StoreId };
        db.IdentityAccounts.Add(account); db.StaffMembers.Add(staff); db.StaffAssignments.Add(new StaffAssignment { StaffId = account.Id, Role = "Supervisor", StoreId = body.StoreId }); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store manager account created", Resource = $"Staff:{staff.Id};Store:{body.StoreId};Account:{account.Id}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/staff/{staff.Id}", new { staff.Id, staffId = account.Id, staff.Name, staff.Email, staff.Role, staff.StoreId, staff.Active });
    }
    static async Task<IResult> CreatePicker(ManagerBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var name = body.Name?.Trim(); var email = body.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(name) || name.Length is < 2 or > 100 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || !Guid.TryParse(body.StoreId, out _) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || string.IsNullOrWhiteSpace(body.Password) || body.Password.Length < 12)
            return Results.BadRequest(new { error = "Enter a valid name, work email, store, and password of at least 12 characters." });
        if (await db.IdentityAccounts.AnyAsync(x => x.Email == email, ct)) return Results.Conflict(new { error = "An account with this email already exists." });
        var account = new IdentityAccount { Name = name, Email = email!, PasswordHash = PasswordHashing.Hash(body.Password), Role = "Picker", StoreId = body.StoreId };
        var staff = new StaffMember { UserId = account.Id, Name = name, Email = email!, Role = "Picker", StoreId = body.StoreId };
        db.IdentityAccounts.Add(account); db.StaffMembers.Add(staff); db.StaffAssignments.Add(new StaffAssignment { StaffId = account.Id, Role = "Picker", StoreId = body.StoreId });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Picker account created", Resource = $"Staff:{staff.Id};Store:{body.StoreId};Account:{account.Id}" });
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/staff/{staff.Id}", new { staff.Id, staffId = account.Id, staff.Name, staff.Email, staff.Role, staff.StoreId, staff.Active });
    }
    static async Task<IResult> UpdateStaffAssignment(Guid id, StaffAssignmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var staff = await db.StaffMembers.FindAsync([id], ct); if (staff is null) return Results.NotFound();
        if (!Guid.TryParse(body.StoreId, out _) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct)) return Results.BadRequest(new { error = "Select an existing store." });
        var account = await db.IdentityAccounts.FindAsync([staff.UserId], ct); if (account is null) return Results.Conflict(new { error = "Staff member has no managed identity." });
        var role = staff.Role.Equals("Picker", StringComparison.OrdinalIgnoreCase) ? "Picker" : "Supervisor";
        var assignment = await db.StaffAssignments.Where(x => x.StaffId == staff.UserId && x.Active).OrderByDescending(x => x.AssignedAt).FirstOrDefaultAsync(ct);
        if (assignment is null) db.StaffAssignments.Add(new StaffAssignment { StaffId = staff.UserId, Role = role, StoreId = body.StoreId });
        else { assignment.StoreId = body.StoreId; assignment.Role = role; assignment.AssignedAt = DateTimeOffset.UtcNow; }
        staff.StoreId = body.StoreId; account.StoreId = body.StoreId; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Staff store assignment changed", Resource = $"Staff:{id};Store:{body.StoreId}" });
        await db.SaveChangesAsync(ct); return Results.Ok(new { staff.Id, staff.StoreId, role });
    }
    static async Task<IResult> SetStaffActive(Guid id, StaffActiveBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var staff = await db.StaffMembers.FindAsync([id], ct); if (staff is null) return Results.NotFound(); var account = await db.IdentityAccounts.FindAsync([staff.UserId], ct); if (account is null) return Results.Conflict(new { error = "Staff account has no managed identity." });
        staff.Active = body.Active; account.Active = body.Active; foreach (var assignment in await db.StaffAssignments.Where(x => x.StaffId == staff.UserId).ToListAsync(ct)) assignment.Active = body.Active;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = body.Active ? "Staff account activated" : "Staff account deactivated", Resource = $"Staff:{staff.Id};Account:{staff.UserId}" }); await db.SaveChangesAsync(ct); return Results.Ok(new { staff.Id, staffActive = staff.Active, accountActive = account.Active });
    }
    static async Task<IResult> UpdateCampaign(Guid id, CampaignBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.AdminCampaigns.FindAsync([id], ct); if (item is null) return Results.NotFound();
        if (!ValidCampaign(body)) return Results.BadRequest(new { error = "Provide a campaign name, a valid date range, a supported audience, a non-negative optional budget, and an existing coupon code when supplied." });
        if (!string.IsNullOrWhiteSpace(body.CouponCode) && !await db.Coupons.AnyAsync(x => x.Code == body.CouponCode.Trim().ToUpperInvariant(), ct)) return Results.BadRequest(new { error = "The selected coupon code does not exist." });
        var couponCode = string.IsNullOrWhiteSpace(body.CouponCode) ? null : body.CouponCode.Trim().ToUpperInvariant();
        if (couponCode is not null && await db.AdminCampaigns.AnyAsync(x => x.Id != id && x.CouponCode == couponCode, ct)) return Results.Conflict(new { error = "That coupon is already linked to another campaign." });
        item.Name = body.Name.Trim(); item.Description = body.Description?.Trim(); item.CouponCode = couponCode; item.Audience = body.Audience?.Trim() ?? "All"; item.Budget = body.Budget; item.StartsAt = body.StartsAt; item.EndsAt = body.EndsAt; item.IsActive = body.IsActive;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Campaign updated", Resource = $"Campaign:{id}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> DeleteCampaign(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct) { var item = await db.AdminCampaigns.FindAsync([id], ct); if (item is null) return Results.NotFound(); db.AdminCampaigns.Remove(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Campaign deleted", Resource = $"Campaign:{id}" }); await db.SaveChangesAsync(ct); return Results.NoContent(); }
    static async Task<IResult> ListCampaigns(MintoDbContext db, CancellationToken ct)
    {
        var campaigns = await db.AdminCampaigns.OrderByDescending(x => x.CreatedAt).ToListAsync(ct);
        var result = new List<object>();
        foreach (var campaign in campaigns)
        {
            var couponId = campaign.CouponCode is null ? null : await db.Coupons.Where(x => x.Code == campaign.CouponCode).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
            var redemptions = couponId is null ? 0 : await db.CouponRedemptions.CountAsync(x => x.CouponId == couponId, ct);
            var attributedOrders = couponId is null ? 0 : await db.CouponRedemptions.Where(x => x.CouponId == couponId).Join(db.Orders.Where(x => x.CreatedAt >= campaign.StartsAt && x.CreatedAt < campaign.EndsAt), x => x.OrderId, x => x.Id, (redemption, order) => order.Id).CountAsync(ct);
            result.Add(new { campaign.Id, campaign.Name, campaign.Description, campaign.CouponCode, campaign.Audience, campaign.Budget, campaign.StartsAt, campaign.EndsAt, campaign.IsActive, campaign.CreatedAt, redemptions, attributedOrders });
        }
        return Results.Ok(result);
    }
    static async Task<IResult> SaveCity(CityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var name = body.Name?.Trim(); var code = body.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || string.IsNullOrWhiteSpace(code) || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{2,12}$") || !TimeZoneInfo.TryFindSystemTimeZoneById(body.TimeZoneId ?? "Asia/Kolkata", out _)) return Results.BadRequest(new { error = "Enter a city name, a unique 2–12 character code, and a valid time-zone ID." });
        if (await db.Cities.AnyAsync(x => x.Code == code, ct)) return Results.Conflict(new { error = "That city code already exists." });
        var item = new City { Name = name, Code = code, TimeZoneId = body.TimeZoneId ?? "Asia/Kolkata", IsActive = body.IsActive };
        db.Cities.Add(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "City created", Resource = $"City:{item.Id};Code:{code}" }); await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/admin/central/cities/{item.Id}", item);
    }
    static async Task<IResult> UpdateCity(Guid id, CityBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.Cities.FindAsync([id], ct); if (item is null) return Results.NotFound();
        var name = body.Name?.Trim(); var code = body.Code?.Trim().ToUpperInvariant(); var zoneId = body.TimeZoneId ?? "Asia/Kolkata";
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || string.IsNullOrWhiteSpace(code) || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{2,12}$") || !TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out _)) return Results.BadRequest(new { error = "Enter a city name, a unique 2–12 character code, and a valid time-zone ID." });
        if (await db.Cities.AnyAsync(x => x.Id != id && x.Code == code, ct)) return Results.Conflict(new { error = "That city code already exists." });
        item.Name = name; item.Code = code; item.TimeZoneId = zoneId; item.IsActive = body.IsActive;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "City updated", Resource = $"City:{id};Active:{item.IsActive}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> DeleteCity(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await db.Cities.AnyAsync(x => x.Id == id, ct)) return Results.NotFound();
        if (await db.ServiceZones.AnyAsync(x => x.CityId == id, ct)) return Results.Conflict(new { error = "Remove or reassign this city’s service zones before deleting it." });
        var item = await db.Cities.FindAsync([id], ct); db.Cities.Remove(item!); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "City deleted", Resource = $"City:{id}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> SaveServiceZone(ServiceZoneBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await db.Cities.AnyAsync(x => x.Id == body.CityId && x.IsActive, ct) || !Guid.TryParse(body.StoreId, out _) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 120 || !ServiceZoneBoundary.IsValid(body.BoundaryGeoJson)) return Results.BadRequest(new { error = "Choose an active city and store, enter a zone name, and provide a valid closed GeoJSON Polygon." });
        var name = body.Name.Trim(); if (await db.ServiceZones.AnyAsync(x => x.CityId == body.CityId && x.Name == name, ct)) return Results.Conflict(new { error = "A zone with that name already exists in this city." });
        var zone = new ServiceZone { CityId = body.CityId, Name = name, StoreId = body.StoreId, BoundaryGeoJson = body.BoundaryGeoJson, IsActive = body.IsActive };
        db.ServiceZones.Add(zone); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Service zone created", Resource = $"Zone:{zone.Id};City:{zone.CityId};Store:{zone.StoreId}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/zones/{zone.Id}", zone);
    }
    static async Task<IResult> UpdateServiceZone(Guid id, ServiceZoneBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var zone = await db.ServiceZones.FindAsync([id], ct); if (zone is null) return Results.NotFound();
        if (!await db.Cities.AnyAsync(x => x.Id == body.CityId && x.IsActive, ct) || !Guid.TryParse(body.StoreId, out _) || !await db.Stores.AnyAsync(x => x.Id.ToString() == body.StoreId, ct) || string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 120 || !ServiceZoneBoundary.IsValid(body.BoundaryGeoJson)) return Results.BadRequest(new { error = "Choose an active city and store, enter a zone name, and provide a valid closed GeoJSON Polygon." });
        var name = body.Name.Trim(); if (await db.ServiceZones.AnyAsync(x => x.Id != id && x.CityId == body.CityId && x.Name == name, ct)) return Results.Conflict(new { error = "A zone with that name already exists in this city." });
        zone.CityId = body.CityId; zone.Name = name; zone.StoreId = body.StoreId; zone.BoundaryGeoJson = body.BoundaryGeoJson; zone.IsActive = body.IsActive; zone.UpdatedAt = DateTimeOffset.UtcNow;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Service zone updated", Resource = $"Zone:{id};Active:{zone.IsActive}" }); await db.SaveChangesAsync(ct); return Results.Ok(zone);
    }
    static async Task<IResult> DeleteServiceZone(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var zone = await db.ServiceZones.FindAsync([id], ct); if (zone is null) return Results.NotFound(); db.ServiceZones.Remove(zone); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Service zone deleted", Resource = $"Zone:{id};Store:{zone.StoreId}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> CheckServiceZone(Guid id, decimal latitude, decimal longitude, MintoDbContext db, CancellationToken ct)
    {
        var zone = await db.ServiceZones.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct); if (zone is null) return Results.NotFound();
        var contains = ServiceZoneBoundary.Contains(zone.BoundaryGeoJson, latitude, longitude);
        return Results.Ok(new { zoneId = id, zone.Name, latitude, longitude, serviceable = contains });
    }
    static async Task<IResult> CustomerWorkspace(string id, MintoDbContext db, CancellationToken ct)
    {
        var customer = await db.CustomerAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct); if (customer is null) return Results.NotFound();
        var orders = await db.Orders.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Take(100).Select(x => new { x.Id, x.Status, x.Total, x.PaymentMethod, x.PaymentCompleted, x.CreatedAt, x.StoreId }).ToListAsync(ct);
        var addresses = await db.CustomerAddresses.AsNoTracking().Where(x => x.CustomerId == id).ToListAsync(ct);
        var wallet = await db.CustomerWallets.AsNoTracking().SingleOrDefaultAsync(x => x.CustomerId == id, ct);
        var walletEntries = await db.WalletEntries.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct);
        var referrals = await db.Referrals.AsNoTracking().Where(x => x.ReferrerId == id || x.ReferredCustomerId == id).ToListAsync(ct);
        return Results.Ok(new { profile = customer, orders, addresses, wallet = new { balance = wallet?.Balance ?? 0m, entries = walletEntries }, referrals });
    }
    static bool ValidCampaign(CampaignBody body) => !string.IsNullOrWhiteSpace(body.Name) && body.Name.Length <= 160 && body.EndsAt > body.StartsAt && (body.Audience is "All" or "NewCustomers" or "ReturningCustomers" or "InactiveCustomers") && (body.Budget is null or >= 0) && (string.IsNullOrWhiteSpace(body.CouponCode) || body.CouponCode.Length <= 64);
    static async Task<IResult> CreatePayout(PayoutBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var payeeType = body.PayeeType?.Trim();
        if (string.IsNullOrWhiteSpace(payeeType) || payeeType.Length > 40 || string.IsNullOrWhiteSpace(body.PayeeId) || body.PayeeId.Length > 100 || body.Amount <= 0 || body.Amount > 9_999_999.99m || !new[] { "Rider", "Picker", "Store", "Supplier" }.Contains(payeeType, StringComparer.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "Choose a supported partner, and a positive INR amount up to ₹9,999,999.99." });
        var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == payeeType && x.PayeeId == body.PayeeId.Trim(), ct);
        if (account is null || !account.DetailsSubmitted || !account.PayoutsEnabled) return Results.Conflict(new { error = "Complete Stripe Connect onboarding and wait until payout capability is enabled before preparing a payout." });
        var item = new AdminPayout { PayeeType = payeeType, PayeeId = account.StripeAccountId, RecipientId = body.PayeeId.Trim(), Amount = body.Amount, Note = body.Note?.Trim(), CreatedBy = Actor(user), Status = "Prepared" }; db.AdminPayouts.Add(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Payout prepared", Resource = $"Payout:{item.Id};Partner:{payeeType}:{body.PayeeId};Amount:{item.Amount}" }); await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/payouts/{item.Id}", item);
    }
    static async Task<IResult> StartPayoutAccountOnboarding(PayoutOnboardingBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        var type = body.PayeeType?.Trim(); var payeeId = body.PayeeId?.Trim(); var email = body.Email?.Trim().ToLowerInvariant(); var name = body.Name?.Trim();
        if (type is null || !new[] { "Rider", "Picker", "Store", "Supplier" }.Contains(type, StringComparer.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(payeeId) || payeeId.Length > 100 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email || string.IsNullOrWhiteSpace(name) || name.Length > 120) return Results.BadRequest(new { error = "Provide a supported partner type, partner ID, legal contact name, and valid email." });
        type = new[] { "Rider", "Picker", "Store", "Supplier" }.Single(x => x.Equals(type, StringComparison.OrdinalIgnoreCase));
        var exists = type switch
        {
            "Rider" => await db.Riders.AnyAsync(x => x.Id == payeeId, ct),
            "Picker" => await db.IdentityAccounts.AnyAsync(x => x.Id == payeeId && x.Role == "Picker" && x.Active, ct),
            "Store" => Guid.TryParse(payeeId, out var storeId) && await db.Stores.AnyAsync(x => x.Id == storeId, ct),
            "Supplier" => Guid.TryParse(payeeId, out var supplierId) && await db.Suppliers.AnyAsync(x => x.Id == supplierId, ct),
            _ => false
        };
        if (!exists) return Results.NotFound(new { error = "The selected partner record does not exist or is inactive." });
        try
        {
            var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.PayeeType == type && x.PayeeId == payeeId, ct);
            var link = await stripe.CreateConnectedAccountOnboardingLinkAsync(email!, name!, type, payeeId, account?.StripeAccountId, ct);
            if (account is null) { account = new StripeConnectedAccount { PayeeType = type, PayeeId = payeeId, StripeAccountId = link.AccountId, DetailsSubmitted = link.DetailsSubmitted, PayoutsEnabled = link.PayoutsEnabled }; db.StripeConnectedAccounts.Add(account); }
            else { if (account.StripeAccountId != link.AccountId) return Results.Conflict(new { error = "A different Stripe account is already linked to this partner." }); account.DetailsSubmitted = link.DetailsSubmitted; account.PayoutsEnabled = link.PayoutsEnabled; account.UpdatedAt = DateTimeOffset.UtcNow; }
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stripe payout onboarding link created", Resource = $"Partner:{type}:{payeeId};StripeAccount:{account.StripeAccountId}" }); await db.SaveChangesAsync(ct);
            return Results.Ok(new { account.PayeeType, account.PayeeId, account.StripeAccountId, account.DetailsSubmitted, account.PayoutsEnabled, onboardingUrl = link.Url });
        }
        catch (StripeRequestException exception) { return Results.Problem("Stripe could not create the partner onboarding link.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out while preparing onboarding.", statusCode: 504); }
        catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message }); }
    }
    static async Task<IResult> LinkStripeSession(Guid orderId, StripeSessionBody body, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([orderId], ct); if (order is null) return Results.NotFound();
        if (string.IsNullOrWhiteSpace(body.CheckoutSessionId) || !body.CheckoutSessionId.StartsWith("cs_", StringComparison.Ordinal)) return Results.BadRequest(new { error = "Enter a Stripe Checkout Session ID." });
        try
        {
            if (!await stripe.VerifyPaidCheckoutSessionAsync(body.CheckoutSessionId, order.Id, order.Total, ct)) return Results.Conflict(new { error = "Stripe does not show a paid INR checkout for this order and exact amount." });
            var intentId = await stripe.GetCheckoutPaymentIntentAsync(body.CheckoutSessionId, ct); if (string.IsNullOrWhiteSpace(intentId)) return Results.Conflict(new { error = "The paid checkout has no PaymentIntent to refund." });
            var payment = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == orderId, ct);
            if (payment is null) { payment = new PaymentRecord { OrderId = orderId, CustomerId = order.CustomerId, Method = "Stripe", Amount = order.Total }; db.Payments.Add(payment); }
            if (payment.Reference is not null && payment.Reference != intentId) return Results.Conflict(new { error = "A different payment provider reference is already linked to this order." });
            payment.Method = "Stripe"; payment.Reference = intentId; payment.Status = "Succeeded"; order.PaymentCompleted = true;
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stripe payment verified and linked", Resource = $"Order:{orderId};PaymentIntent:{intentId}" }); await db.SaveChangesAsync(ct); return Results.Ok(payment);
        }
        catch (StripeRequestException exception) { return Results.Problem("Stripe could not verify this checkout session.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out.", statusCode: 504); }
    }
    static async Task<IResult> ExecutePayout(Guid id, MintoDbContext db, ClaimsPrincipal user, StripeOperations stripe, CancellationToken ct)
    {
        var item = await db.AdminPayouts.FindAsync([id], ct); if (item is null) return Results.NotFound();
        var retrying = item.Status is "Stripe:failed" or "Stripe:canceled";
        if (item.Status != "Prepared" && !retrying) return Results.Conflict(new { error = "Only prepared or provider-failed payouts can be executed." });
        if (retrying) { item.ProviderReference = null; item.ProviderAttemptId = Guid.NewGuid(); item.Status = "Prepared"; await db.SaveChangesAsync(ct); }
        else if (item.ProviderAttemptId is null) { item.ProviderAttemptId = Guid.NewGuid(); await db.SaveChangesAsync(ct); }
        try
        {
            if (string.IsNullOrWhiteSpace(item.ProviderTransferReference))
            {
                var transfer = await stripe.TransferToConnectedAccountAsync(item, ct);
                item.ProviderTransferReference = transfer.Id;
                await db.SaveChangesAsync(ct);
            }
            var result = await stripe.PayoutAsync(item, ct); await db.Entry(item).ReloadAsync(ct); item.ProviderReference = result.Id; if (item.Status == "Prepared") item.Status = $"Stripe:{result.Status}"; item.ConfirmedAt = DateTimeOffset.UtcNow;
            db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Stripe payout executed", Resource = $"Payout:{id};StripePayout:{result.Id};Status:{result.Status}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
        }
        catch (InvalidOperationException exception) { return Results.BadRequest(new { error = exception.Message }); }
        catch (StripeRequestException exception) { return Results.Problem("Stripe did not accept this payout request. The payout remains prepared.", statusCode: 502, extensions: new Dictionary<string, object?> { ["providerRequestId"] = exception.RequestId }); }
        catch (HttpRequestException) { return Results.Problem("Stripe could not be reached. Retry this same payout; Stripe idempotency prevents duplicate execution.", statusCode: 502); }
        catch (TaskCanceledException) { return Results.Problem("Stripe timed out. Retry this same payout; Stripe idempotency prevents duplicate execution.", statusCode: 504); }
    }
    static async Task<IResult> SaveRolePermission(RolePermissionBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var role = body.Role?.Trim(); var permission = body.Permission?.Trim();
        if (string.IsNullOrWhiteSpace(role) || role.Length > 64 || string.IsNullOrWhiteSpace(permission) || !PermissionCatalog.Contains(permission, StringComparer.Ordinal) || role.Equals("Admin", StringComparison.OrdinalIgnoreCase)) return Results.BadRequest(new { error = "Choose a supported non-admin role and a permission from the platform permission catalog." });
        var item = await db.RolePermissionGrants.SingleOrDefaultAsync(x => x.Role == role && x.Permission == permission, ct);
        if (item is null) { item = new RolePermissionGrant { Role = role, Permission = permission, Enabled = body.Enabled }; db.RolePermissionGrants.Add(item); } else { item.Enabled = body.Enabled; item.UpdatedAt = DateTimeOffset.UtcNow; }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Role permission updated", Resource = $"Role:{body.Role};Permission:{body.Permission};Enabled:{body.Enabled}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> UpdateStoreOperations(Guid id, StoreOperationsBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var store = await db.Stores.FindAsync([id], ct); if (store is null) return Results.NotFound();
        if (body.DeliveryRadiusKm is < 0.1m or > 100 || body.City?.Length > 120 || body.Zone?.Length > 120 || body.Latitude is < -90 or > 90 || body.Longitude is < -180 or > 180) return Results.BadRequest(new { error = "Provide a valid coordinate, delivery radius, city, and zone." });
        store.IsDarkStore = body.IsDarkStore; store.City = body.City?.Trim(); store.Zone = body.Zone?.Trim(); store.Latitude = body.Latitude; store.Longitude = body.Longitude; store.DeliveryRadiusKm = body.DeliveryRadiusKm;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store type and service area updated", Resource = $"Store:{id};Dark:{store.IsDarkStore};City:{store.City};Zone:{store.Zone}" }); await db.SaveChangesAsync(ct); return Results.Ok(store);
    }
    static async Task<IResult> UpdateDarkStoreOperations(Guid id, DarkStoreOperationsBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var store = await db.Stores.FindAsync([id], ct); if (store is null) return Results.NotFound();
        if (body.OrderCapacity is < 0 or > 100_000 || body.DeliveryRadiusKm is < 0.1m or > 100 || body.OpensAt == body.ClosesAt || (body.CityId.HasValue && !await db.Cities.AnyAsync(x => x.Id == body.CityId && x.IsActive, ct)) || (body.ZoneId.HasValue && !await db.ServiceZones.AnyAsync(x => x.Id == body.ZoneId && x.IsActive && x.CityId == body.CityId && x.StoreId == id.ToString(), ct)) || (!string.IsNullOrWhiteSpace(body.ManagerId) && !await db.IdentityAccounts.AnyAsync(x => x.Id == body.ManagerId && x.Role == "Manager" && x.Active && x.StoreId == id.ToString(), ct))) return Results.BadRequest(new { error = "Check operating hours, capacity, radius, active city, an assigned zone, and an active manager assigned to this store." });
        store.IsDarkStore = body.Enabled; store.IsOpen = body.IsOpen; store.OrderCapacity = body.OrderCapacity; store.OpensAt = body.OpensAt; store.ClosesAt = body.ClosesAt; store.DeliveryRadiusKm = body.DeliveryRadiusKm;
        store.City = body.CityId is null ? store.City : await db.Cities.Where(x => x.Id == body.CityId).Select(x => x.Name).SingleAsync(ct);
        store.Zone = body.ZoneId is null ? store.Zone : await db.ServiceZones.Where(x => x.Id == body.ZoneId).Select(x => x.Name).SingleAsync(ct);
        store.DarkStoreManagerId = body.ManagerId;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Dark store operating settings updated", Resource = $"Store:{id};Enabled:{store.IsDarkStore};Open:{store.IsOpen};Capacity:{store.OrderCapacity};City:{store.City};Zone:{store.Zone}" });
        await db.SaveChangesAsync(ct); return Results.Ok(store);
    }
    static async Task<IResult> UpdateGlobalPrice(Guid productId, GlobalPriceBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (body.Price <= 0 || body.Price > 9_999_999.99m || string.IsNullOrWhiteSpace(body.Reason) || body.Reason.Trim().Length > 300) return Results.BadRequest(new { error = "Enter a positive global price up to ₹9,999,999.99 and a reason up to 300 characters." });
        var product = await db.Products.FindAsync([productId], ct); if (product is null) return Results.NotFound();
        var previous = product.Price; product.Price = body.Price; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Global product price updated", Resource = $"Product:{productId};From:{previous};To:{body.Price};Reason:{body.Reason.Trim()}" }); await db.SaveChangesAsync(ct); return Results.Ok(new { product.Id, product.Price });
    }
    static async Task<IResult> DeleteStorePrice(Guid productId, string storeId, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.StoreProductPrices.FindAsync([productId, storeId], ct); if (item is null) return Results.NotFound();
        db.StoreProductPrices.Remove(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Store price override removed", Resource = $"Product:{productId};Store:{storeId};Fallback:Global" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> ReconciliationReport(DateTimeOffset? from, DateTimeOffset? to, MintoDbContext db, CancellationToken ct)
    {
        var start = from ?? DateTimeOffset.UtcNow.AddDays(-366); var end = to ?? DateTimeOffset.UtcNow;
        if (end <= start || end - start > TimeSpan.FromDays(366)) return Results.BadRequest(new { error = "Choose a valid date range up to 366 days." });
        var rows = new List<ReconciliationSource>();
        rows.AddRange(await (from payment in db.Payments join order in db.Orders on payment.OrderId equals order.Id where payment.Status == "Succeeded" && order.CreatedAt >= start && order.CreatedAt < end select new ReconciliationSource("Payment", payment.Id.ToString(), order.Id.ToString(), payment.Method, payment.Status, payment.Amount, payment.Reference, order.CreatedAt)).ToListAsync(ct));
        rows.AddRange(await (from refund in db.Refunds join order in db.Orders on refund.OrderId equals order.Id where refund.Status == ReviewStatus.Approved && refund.ProviderStatus == "succeeded" && refund.CreatedAt >= start && refund.CreatedAt < end select new ReconciliationSource("Refund", refund.Id.ToString(), order.Id.ToString(), "Refund", refund.ProviderStatus ?? "Succeeded", refund.Amount, refund.ProviderRefundId, refund.CreatedAt)).ToListAsync(ct));
        rows.AddRange(await db.CashSettlements.Where(x => x.SettledAt != null && x.SettledAt >= start && x.SettledAt < end).Select(x => new ReconciliationSource("Settlement", x.Id.ToString(), x.RiderId, "Cash", "Settled", x.CollectedAmount, null, x.SettledAt!.Value)).ToListAsync(ct));
        rows.AddRange(await db.AdminPayouts.Where(x => x.ProviderReference != null && x.ConfirmedAt != null && x.ConfirmedAt >= start && x.ConfirmedAt < end).Select(x => new ReconciliationSource("Payout", x.Id.ToString(), x.RecipientId ?? x.PayeeId, x.PayeeType, x.Status, x.Amount, x.ProviderReference, x.ConfirmedAt!.Value)).ToListAsync(ct));
        var reconciliations = await db.FinancialReconciliations.AsNoTracking().ToListAsync(ct);
        var lookup = reconciliations.ToDictionary(x => (x.SourceType, x.SourceId));
        var result = rows.Select(row => new { row.SourceType, row.SourceId, row.RelatedId, row.Method, row.SourceStatus, row.ExpectedAmount, row.SourceReference, row.CreatedAt, Reconciliation = lookup.GetValueOrDefault((row.SourceType, row.SourceId)) }).OrderByDescending(x => x.CreatedAt).ToList();
        return Results.Ok(new { from = start, to = end, totals = new { records = result.Count, payments = result.Count(x => x.SourceType == "Payment"), refunds = result.Count(x => x.SourceType == "Refund"), settlements = result.Count(x => x.SourceType == "Settlement"), payouts = result.Count(x => x.SourceType == "Payout"), matched = result.Count(x => x.Reconciliation?.Status == "Matched"), exceptions = result.Count(x => x.Reconciliation?.Status == "Exception"), unreconciled = result.Count(x => x.Reconciliation is null) }, records = result });
    }
    static async Task<IResult> ReconcileFinancialRecord(string sourceType, string sourceId, ReconciliationBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (body.ActualAmount < 0 || string.IsNullOrWhiteSpace(body.ExternalReference) || body.ExternalReference.Trim().Length > 200 || (body.Note?.Length ?? 0) > 1000) return Results.BadRequest(new { error = "Provide a non-negative actual amount, an external reference, and a note up to 1,000 characters." });
        var key = sourceType.ToLowerInvariant(); var validId = Guid.TryParse(sourceId, out var id);
        decimal? expected = !validId ? null : key switch
        {
            "payment" => await db.Payments.Where(x => x.Id == id && x.Status == "Succeeded").Select(x => (decimal?)x.Amount).SingleOrDefaultAsync(ct),
            "refund" => await db.Refunds.Where(x => x.Id == id && x.Status == ReviewStatus.Approved && x.ProviderStatus == "succeeded").Select(x => (decimal?)x.Amount).SingleOrDefaultAsync(ct),
            "settlement" => await db.CashSettlements.Where(x => x.Id == id && x.SettledAt != null).Select(x => (decimal?)x.CollectedAmount).SingleOrDefaultAsync(ct),
            "payout" => await db.AdminPayouts.Where(x => x.Id == id && x.ProviderReference != null).Select(x => (decimal?)x.Amount).SingleOrDefaultAsync(ct),
            _ => null
        };
        if (expected is null) return Results.NotFound(new { error = "The completed source transaction was not found." });
        var normalizedType = char.ToUpperInvariant(key[0]) + key[1..];
        var item = await db.FinancialReconciliations.SingleOrDefaultAsync(x => x.SourceType == normalizedType && x.SourceId == sourceId, ct);
        if (item is null) { item = new FinancialReconciliation { SourceType = normalizedType, SourceId = sourceId, ExpectedAmount = expected.Value, ActualAmount = body.ActualAmount, ExternalReference = body.ExternalReference.Trim(), Status = expected.Value == body.ActualAmount ? "Matched" : "Exception", Note = body.Note?.Trim(), ReconciledBy = Actor(user) }; db.FinancialReconciliations.Add(item); }
        else { item.ExpectedAmount = expected.Value; item.ActualAmount = body.ActualAmount; item.ExternalReference = body.ExternalReference.Trim(); item.Status = expected.Value == body.ActualAmount ? "Matched" : "Exception"; item.Note = body.Note?.Trim(); item.ReconciledBy = Actor(user); item.ReconciledAt = DateTimeOffset.UtcNow; }
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = $"Financial record reconciled: {item.Status}", Resource = $"{normalizedType}:{sourceId};Expected:{expected};Actual:{body.ActualAmount};Reference:{item.ExternalReference}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> AdminAnalytics(DateTimeOffset? from, DateTimeOffset? to, string? storeId, MintoDbContext db, CancellationToken ct)
    {
        var start = from ?? DateTimeOffset.UtcNow.AddDays(-30); var end = to ?? DateTimeOffset.UtcNow;
        if (end <= start || end - start > TimeSpan.FromDays(366)) return Results.BadRequest(new { error = "Choose a date range up to 366 days." });
        var q = db.Orders.Where(x => x.CreatedAt >= start && x.CreatedAt < end); if (!string.IsNullOrWhiteSpace(storeId)) q = q.Where(x => x.StoreId == storeId);
        var rows = await q.GroupBy(x => x.CreatedAt.Date).OrderBy(x => x.Key).Select(x => new { date = x.Key, orders = x.Count(), grossSales = x.Sum(o => o.Total), paidOrders = x.Count(o => o.PaymentCompleted), cancelled = x.Count(o => o.Status == OrderStatus.Cancelled), delivered = x.Count(o => o.Status == OrderStatus.Delivered), averageOrderValue = x.Average(o => o.Total) }).ToListAsync(ct);
        var refunds = await db.Refunds.Where(x => x.CreatedAt >= start && x.CreatedAt < end && x.Status == ReviewStatus.Approved && q.Any(order => order.Id == x.OrderId)).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var stores = await q.GroupBy(x => x.StoreId).Select(x => new { storeId = x.Key, orders = x.Count(), grossSales = x.Sum(o => o.Total), delivered = x.Count(o => o.Status == OrderStatus.Delivered), cancelled = x.Count(o => o.Status == OrderStatus.Cancelled) }).OrderByDescending(x => x.grossSales).ToListAsync(ct);
        var totalOrders = rows.Sum(x => x.orders); var gross = rows.Sum(x => x.grossSales); var cancelled = rows.Sum(x => x.cancelled); var delivered = rows.Sum(x => x.delivered);
        return Results.Ok(new { from = start, to = end, storeId, totals = new { orders = totalOrders, grossSales = gross, netSales = gross - refunds, refunds, paidOrders = rows.Sum(x => x.paidOrders), cancelled, delivered, averageOrderValue = totalOrders == 0 ? 0m : gross / totalOrders, cancellationRate = totalOrders == 0 ? 0m : Math.Round((decimal)cancelled * 100m / totalOrders, 2), deliveryRate = totalOrders == 0 ? 0m : Math.Round((decimal)delivered * 100m / totalOrders, 2) }, daily = rows, byStore = stores });
    }
    record CampaignBody(string Name, string? Description, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsActive, string? CouponCode = null, string? Audience = "All", decimal? Budget = null);
    record ManagerBody(string Name, string Email, string StoreId, string Password);
    record StaffActiveBody(bool Active);
    record StaffAssignmentBody(string StoreId);
    record SkuBody(string? SkuCode);
    record CityBody(string Name, string Code, string? TimeZoneId = "Asia/Kolkata", bool IsActive = true);
    record ServiceZoneBody(Guid CityId, string Name, string StoreId, string BoundaryGeoJson, bool IsActive = true);
    record PayoutBody(string PayeeType, string PayeeId, decimal Amount, string? Note);
    record PayoutOnboardingBody(string PayeeType, string PayeeId, string Name, string Email);
    record StripeSessionBody(string CheckoutSessionId);
    record RolePermissionBody(string Role, string Permission, bool Enabled);
    record StoreOperationsBody(bool IsDarkStore, string? City, string? Zone, decimal Latitude, decimal Longitude, decimal DeliveryRadiusKm);
    record DarkStoreOperationsBody(bool Enabled, bool IsOpen, int OrderCapacity, TimeOnly OpensAt, TimeOnly ClosesAt, decimal DeliveryRadiusKm, Guid? CityId = null, Guid? ZoneId = null, string? ManagerId = null);
    record GlobalPriceBody(decimal Price, string? Reason);
    static readonly string[] PermissionCatalog = ["orders.read", "orders.manage", "stores.read", "stores.manage", "catalog.read", "catalog.manage", "customers.read", "customers.manage", "staff.read", "staff.manage", "partners.manage", "finance.read", "finance.manage", "marketing.read", "marketing.manage", "analytics.read", "access.manage", "configuration.manage"];
    static async Task<IResult> CancelOrder(Guid id, CancellationBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var reason = body.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500) return Results.BadRequest(new { error = "Enter a cancellation reason up to 500 characters." });
        var order = await db.Orders.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return Results.NotFound();
        if (order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.OutForDelivery) return Results.Conflict(new { error = "This order can no longer be cancelled from the admin queue." });
        order.Status = OrderStatus.Cancelled; order.CancellationReason = reason; order.CancelledBy = Actor(user); order.CancelledAt = DateTimeOffset.UtcNow; order.Version++;
        foreach (var line in order.Lines)
        {
            if (!string.IsNullOrWhiteSpace(order.StoreId))
            {
                var stock = await db.StoreInventory.FindAsync([line.ProductId, order.StoreId], ct);
                if (stock is not null) { stock.Available += line.Quantity; stock.Reserved = Math.Max(0, stock.Reserved - line.Quantity); stock.Version++; }
                db.StockMovements.Add(new StockMovement { ProductId = line.ProductId, StoreId = order.StoreId, Type = "Order cancellation reserve released", QuantityDelta = line.Quantity, Reason = reason, ActorId = Actor(user), Reference = id.ToString() });
            }
            else
            {
                var stock = await db.Inventory.FindAsync([line.ProductId], ct);
                if (stock is not null) { stock.Available += line.Quantity; stock.Reserved = Math.Max(0, stock.Reserved - line.Quantity); stock.Version++; }
            }
        }
        if (order.WalletApplied > 0)
        {
            var wallet = await db.CustomerWallets.FindAsync([order.CustomerId], ct) ?? new CustomerWallet { CustomerId = order.CustomerId };
            wallet.Balance += order.WalletApplied; db.CustomerWallets.Update(wallet);
            db.WalletEntries.Add(new WalletEntry { CustomerId = order.CustomerId, OrderId = id, Amount = order.WalletApplied, Type = "OrderRefund", Description = $"Admin cancellation wallet restoration: {reason}" });
        }
        Guid? refundId = null;
        if (order.PaymentCompleted && order.Total > 0)
        {
            var prior = await db.Refunds.AnyAsync(x => x.OrderId == id && x.Status != ReviewStatus.Rejected, ct);
            if (!prior)
            {
                var refund = new Refund { OrderId = id, CustomerId = order.CustomerId, Amount = order.Total };
                db.Refunds.Add(refund); refundId = refund.Id;
            }
        }
        db.OrderEvents.Add(new OrderEvent { OrderId = id, Status = "Cancelled", ActorId = Actor(user), Note = reason });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Admin cancelled order", Resource = $"Order:{id};Reason:{reason};Refund:{refundId}" });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "The order or inventory changed. Refresh the queue before retrying." }); }
        return Results.Ok(new { orderId = id, status = order.Status, cancellationReason = order.CancellationReason, refundId, refundStatus = refundId is null ? null : "Pending review", paymentProviderExecution = "Not performed" });
    }
    static async Task<IResult> AddProductImage(Guid productId, ProductImageBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId, ct)) return Results.NotFound();
        if (!IsHttpsUrl(body.Url) || body.SortOrder < 0 || (body.AltText?.Length ?? 0) > 300) return Results.BadRequest(new { error = "Provide an HTTPS image URL, an optional alt text up to 300 characters, and a non-negative sort order." });
        var image = new ProductImage { ProductId = productId, Url = body.Url.Trim(), AltText = body.AltText?.Trim(), SortOrder = body.SortOrder };
        db.ProductImages.Add(image); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Product image added", Resource = $"Product:{productId};Image:{image.Id}" });
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/product-images/{image.Id}", image);
    }
    static async Task<IResult> DeleteProductImage(Guid id, MintoDbContext db, ClaimsPrincipal user, ProductImageStorage storage, CancellationToken ct)
    {
        var image = await db.ProductImages.FindAsync([id], ct); if (image is null) return Results.NotFound();
        if (image.ObjectKey is not null) { try { await storage.DeleteAsync(image.ObjectKey, ct); } catch (Amazon.S3.AmazonS3Exception) { return Results.Problem("The stored image could not be removed. The catalog record was left unchanged.", statusCode: 502); } }
        db.ProductImages.Remove(image); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Product image removed", Resource = $"Product:{image.ProductId};Image:{id}" });
        await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> UploadProductImage(Guid productId, HttpRequest request, MintoDbContext db, ProductImageStorage storage, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId, ct)) return Results.NotFound();
        if (!request.HasFormContentType || request.ContentLength is > 10_500_000) return Results.BadRequest(new { error = "Upload one image no larger than 10 MB." });
        var form = await request.ReadFormAsync(ct); if (form.Files.Count != 1) return Results.BadRequest(new { error = "Upload exactly one image file." });
        var file = form.Files[0]; var altText = form["altText"].ToString(); var sortOrder = int.TryParse(form["sortOrder"], out var order) ? order : 0;
        if (sortOrder < 0 || altText.Length > 300) return Results.BadRequest(new { error = "Alt text must be at most 300 characters and order cannot be negative." });
        StoredImage stored;
        try { stored = await storage.SaveAsync(productId, file, ct); }
        catch (InvalidDataException exception) { return Results.BadRequest(new { error = exception.Message }); }
        catch (InvalidOperationException exception) { return Results.Problem(exception.Message, statusCode: 503); }
        catch (Amazon.S3.AmazonS3Exception) { return Results.Problem("Object storage did not accept the image. No catalog image record was created.", statusCode: 502); }
        var image = new ProductImage { ProductId = productId, Url = stored.Url, ObjectKey = stored.Key, AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim(), SortOrder = sortOrder };
        db.ProductImages.Add(image); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Product image uploaded", Resource = $"Product:{productId};Image:{image.Id};Key:{stored.Key}" });
        try { await db.SaveChangesAsync(ct); }
        catch { try { await storage.DeleteAsync(stored.Key, ct); } catch (Amazon.S3.AmazonS3Exception) { } throw; }
        return Results.Created($"/api/v1/admin/central/product-images/{image.Id}", image);
    }
    static async Task<IResult> UpdateProductImage(Guid id, ProductImageBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var image = await db.ProductImages.FindAsync([id], ct); if (image is null) return Results.NotFound();
        if (!IsHttpsUrl(body.Url) || body.SortOrder < 0 || (body.AltText?.Length ?? 0) > 300) return Results.BadRequest(new { error = "Provide an HTTPS image URL, optional alt text up to 300 characters, and a non-negative sort order." });
        image.Url = body.Url.Trim(); image.AltText = body.AltText?.Trim(); image.SortOrder = body.SortOrder;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Product image updated", Resource = $"Product:{image.ProductId};Image:{id};SortOrder:{image.SortOrder}" });
        await db.SaveChangesAsync(ct); return Results.Ok(image);
    }
    static async Task<IResult> CreateBanner(BannerBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!ValidBanner(body)) return Results.BadRequest(new { error = "Enter a title, HTTPS image URL, valid placement, and an end time after the start time." });
        var banner = new MarketingBanner { Title = body.Title.Trim(), ImageUrl = body.ImageUrl.Trim(), AltText = body.AltText?.Trim(), TargetUrl = NormalizeTarget(body.TargetUrl), Placement = body.Placement.Trim().ToLowerInvariant(), StartsAt = body.StartsAt, EndsAt = body.EndsAt, IsActive = body.IsActive };
        db.MarketingBanners.Add(banner); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Marketing banner created", Resource = $"Banner:{banner.Id};Placement:{banner.Placement}" });
        await db.SaveChangesAsync(ct); return Results.Created($"/api/v1/admin/central/banners/{banner.Id}", banner);
    }
    static async Task<IResult> UpdateBanner(Guid id, BannerBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var banner = await db.MarketingBanners.FindAsync([id], ct); if (banner is null) return Results.NotFound();
        if (!ValidBanner(body)) return Results.BadRequest(new { error = "Enter a title, HTTPS image URL, valid placement, and an end time after the start time." });
        banner.Title = body.Title.Trim(); banner.ImageUrl = body.ImageUrl.Trim(); banner.AltText = body.AltText?.Trim(); banner.TargetUrl = NormalizeTarget(body.TargetUrl); banner.Placement = body.Placement.Trim().ToLowerInvariant(); banner.StartsAt = body.StartsAt; banner.EndsAt = body.EndsAt; banner.IsActive = body.IsActive;
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Marketing banner updated", Resource = $"Banner:{id};Active:{banner.IsActive}" });
        await db.SaveChangesAsync(ct); return Results.Ok(banner);
    }
    static async Task<IResult> DeleteBanner(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var banner = await db.MarketingBanners.FindAsync([id], ct); if (banner is null) return Results.NotFound();
        db.MarketingBanners.Remove(banner); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Marketing banner deleted", Resource = $"Banner:{id}" });
        await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static async Task<IResult> AdjustWallet(string customerId, WalletAdjustmentBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var reason = body.Reason?.Trim();
        if (body.RequestId == Guid.Empty || body.Amount == 0 || body.Amount > 100000 || body.Amount < -100000 || string.IsNullOrWhiteSpace(reason) || reason.Length > 300) return Results.BadRequest(new { error = "Provide a request ID, a non-zero adjustment up to ₹100,000, and a reason up to 300 characters." });
        var previous = await db.WalletEntries.AsNoTracking().SingleOrDefaultAsync(x => x.AdminRequestId == body.RequestId, ct);
        if (previous is not null)
        {
            if (previous.CustomerId != customerId || previous.Amount != body.Amount || previous.Description != reason) return Results.Conflict(new { error = "This adjustment request ID was already used with different details." });
            var currentBalance = await db.CustomerWallets.Where(x => x.CustomerId == customerId).Select(x => (decimal?)x.Balance).FirstOrDefaultAsync(ct) ?? 0m;
            return Results.Ok(new { customerId, balance = currentBalance, adjustment = body.Amount, alreadyApplied = true });
        }
        var customer = await db.CustomerAccounts.SingleOrDefaultAsync(x => x.Id == customerId, ct); if (customer is null) return Results.NotFound();
        var wallet = await db.CustomerWallets.FindAsync([customerId], ct) ?? new CustomerWallet { CustomerId = customerId };
        if (wallet.Balance + body.Amount < 0) return Results.Conflict(new { error = "This debit exceeds the customer's available wallet balance." });
        wallet.Balance += body.Amount; db.CustomerWallets.Update(wallet);
        db.WalletEntries.Add(new WalletEntry { AdminRequestId = body.RequestId, CustomerId = customerId, Amount = body.Amount, Type = body.Amount > 0 ? "AdminCredit" : "AdminDebit", Description = reason });
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Customer wallet adjusted", Resource = $"Customer:{customerId};Delta:{body.Amount};Reason:{reason}" });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { error = "The wallet changed while this adjustment was being saved. Refresh and try again." }); }
        catch (DbUpdateException) { return Results.Conflict(new { error = "The wallet changed while this adjustment was being saved. Refresh and check the ledger before retrying." }); }
        return Results.Ok(new { customerId, wallet.Balance, adjustment = body.Amount });
    }
    static async Task<IResult> RejectReferral(Guid id, ReferralDecisionBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var referral = await db.Referrals.FindAsync([id], ct); if (referral is null) return Results.NotFound();
        if (referral.ReferredCustomerId is null) return Results.BadRequest(new { error = "Referral codes cannot be rejected as claims; deactivate the code at the identity/marketing layer." });
        if (referral.PointsAwarded != 0 || referral.RewardAmount != 0) return Results.Conflict(new { error = "A referral with an issued reward cannot be rejected here. Use audited wallet adjustments for any correction." });
        var reason = body.Reason?.Trim(); if (string.IsNullOrWhiteSpace(reason) || reason.Length > 300) return Results.BadRequest(new { error = "A rejection reason is required (up to 300 characters)." });
        referral.Status = "Rejected"; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Referral claim rejected", Resource = $"Referral:{id};Reason:{reason}" });
        await db.SaveChangesAsync(ct); return Results.Ok(referral);
    }
    static bool IsHttpsUrl(string? value) => Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo);
    static bool ValidRiderOffer(RiderOfferBody body) => !string.IsNullOrWhiteSpace(body.Title) && body.Title.Trim().Length <= 160 && !string.IsNullOrWhiteSpace(body.Detail) && body.Detail.Trim().Length <= 2000 && body.Reward >= 0 && body.EndsAt > body.StartsAt && (body.OfferType is null || body.OfferType.Trim().Length <= 80);
    static async Task<IResult> SaveRiderOffer(RiderOfferBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!ValidRiderOffer(body)) return Results.BadRequest(new { error = "Enter a title, details, non-negative reward, and a valid date range." });
        var item = new RiderOffer { Title = body.Title.Trim(), Detail = body.Detail.Trim(), Reward = body.Reward, StartsAt = body.StartsAt, EndsAt = body.EndsAt, IsLive = body.IsLive, OfferType = body.OfferType?.Trim() };
        db.RiderOffers.Add(item); db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Rider incentive offer created", Resource = $"RiderOffer:{item.Id};Reward:{item.Reward}" }); await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/admin/central/rider-offers/{item.Id}", item);
    }
    static async Task<IResult> UpdateRiderOffer(Guid id, RiderOfferBody body, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.RiderOffers.FindAsync([id], ct); if (item is null) return Results.NotFound();
        if (!ValidRiderOffer(body)) return Results.BadRequest(new { error = "Enter a title, details, non-negative reward, and a valid date range." });
        item.Title = body.Title.Trim(); item.Detail = body.Detail.Trim(); item.Reward = body.Reward; item.StartsAt = body.StartsAt; item.EndsAt = body.EndsAt; item.IsLive = body.IsLive; item.OfferType = body.OfferType?.Trim();
        db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Rider incentive offer updated", Resource = $"RiderOffer:{id};Live:{item.IsLive}" }); await db.SaveChangesAsync(ct); return Results.Ok(item);
    }
    static async Task<IResult> DeleteRiderOffer(Guid id, MintoDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var item = await db.RiderOffers.FindAsync([id], ct); if (item is null) return Results.NotFound();
        item.IsLive = false; db.AuditEntries.Add(new AuditEntry { ActorId = Actor(user), Action = "Rider incentive offer withdrawn", Resource = $"RiderOffer:{id}" }); await db.SaveChangesAsync(ct); return Results.NoContent();
    }
    static bool ValidBanner(BannerBody b) => !string.IsNullOrWhiteSpace(b.Title) && b.Title.Length <= 120 && IsHttpsUrl(b.ImageUrl) && (b.Placement is "home" or "category" or "campaign") && b.EndsAt > b.StartsAt && (b.TargetUrl is null || b.TargetUrl.StartsWith('/') || IsHttpsUrl(b.TargetUrl)) && (b.AltText?.Length ?? 0) <= 300;
    static string? NormalizeTarget(string? target) => string.IsNullOrWhiteSpace(target) ? null : target.Trim();
    static string Actor(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
    public sealed record CustomerStatusBody(bool Active);
    public sealed record BroadcastBody(string Title, string Message);
    public sealed record PriceBody(string StoreId, decimal Price, string Reason);
    public sealed record CancellationBody(string? Reason);
    public sealed record ProductImageBody(string Url, string? AltText = null, int SortOrder = 0);
    public sealed record BannerBody(string Title, string ImageUrl, string? AltText, string? TargetUrl, string Placement, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsActive);
    public sealed record WalletAdjustmentBody(Guid RequestId, decimal Amount, string? Reason);
    public sealed record ReferralDecisionBody(string? Reason);
    public sealed record ReferralStatusBody(bool Active);
    public sealed record RiderOfferBody(string Title, string Detail, decimal Reward, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsLive = true, string? OfferType = null);
    public sealed record ReconciliationBody(decimal ActualAmount, string ExternalReference, string? Note = null);
    sealed record ReconciliationSource(string SourceType, string SourceId, string RelatedId, string Method, string SourceStatus, decimal ExpectedAmount, string? SourceReference, DateTimeOffset CreatedAt);
}

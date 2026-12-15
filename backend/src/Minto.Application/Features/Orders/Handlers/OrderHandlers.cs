using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Minto.Application.Common.Abstractions.Persistence;
using Minto.Application.Common.Abstractions.Realtime;
using Minto.Application.Features.Orders.Commands;
using Minto.Domain;

namespace Minto.Application.Features.Orders.Handlers;

/// <summary>Creates orders and reserves inventory atomically.</summary>
public sealed class CreateOrderHandler(IMintoDbContext db) : IRequestHandler<CreateOrderCommand, Order>
{
    /// <inheritdoc />
    public async Task<Order> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey) && await db.Orders.Include(order => order.Lines)
            .FirstOrDefaultAsync(order => order.CustomerId == command.CustomerId && order.IdempotencyKey == command.IdempotencyKey, ct) is { } existing) return existing;
        if (command.Lines.Count == 0) throw new ArgumentException("At least one line is required");
        if (string.IsNullOrWhiteSpace(command.Address)) throw new ArgumentException("Delivery address is required");
        if (command.Lines.Any(line => line.Quantity < 1)) throw new ArgumentException("Quantity must be positive");
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        if (!string.IsNullOrWhiteSpace(command.StoreId) && Guid.TryParse(command.StoreId, out var selectedStoreId))
        {
            var store = await db.Stores.FindAsync([selectedStoreId], ct);
            if (store is not null && await db.Orders.CountAsync(x => x.StoreId == command.StoreId && x.Status != OrderStatus.Delivered && x.Status != OrderStatus.Cancelled, ct) >= store.OrderCapacity)
                throw new InvalidOperationException("This store has reached its current order capacity. Choose another delivery time or store.");
        }
        var requested = command.Lines.GroupBy(line => line.ProductId)
            .Select(group => new CreateOrderItem(group.Key, checked(group.Sum(line => line.Quantity)))).ToList();
        var validated = new List<(Product Product, InventoryItem? Stock, StoreInventoryItem? StoreStock, int Quantity, decimal Price)>();
        foreach (var line in requested)
        {
            var product = await db.Products.FindAsync([line.ProductId], ct) ?? throw new KeyNotFoundException("Product not found");
            var storeAvailability = string.IsNullOrWhiteSpace(command.StoreId) ? null : await db.StoreProductAvailability.FindAsync([product.Id, command.StoreId], ct);
            if (!product.IsActive || storeAvailability?.Available == false) throw new InvalidOperationException("Product is unavailable at this store");
            InventoryItem? stock = null; StoreInventoryItem? storeStock = null;
            if (!string.IsNullOrWhiteSpace(command.StoreId))
            {
                storeStock = await db.StoreInventory.FindAsync([product.Id, command.StoreId], ct);
                if (storeStock is null || storeStock.Available < line.Quantity) throw new InvalidOperationException($"Insufficient inventory at this store for {product.Name}");
            }
            else
            {
                stock = await db.Inventory.SingleOrDefaultAsync(item => item.ProductId == product.Id, ct);
                if (stock is null || stock.Available < line.Quantity) throw new InvalidOperationException($"Insufficient inventory for {product.Name}");
            }
            var storePrice = string.IsNullOrWhiteSpace(command.StoreId) ? null : await db.StoreProductPrices.Where(x => x.ProductId == product.Id && x.StoreId == command.StoreId).Select(x => (decimal?)x.Price).FirstOrDefaultAsync(ct);
            validated.Add((product, stock, storeStock, line.Quantity, storePrice ?? product.Price));
        }
        var requiresOpenBoxDelivery = validated.Any(item => IsOpenBoxProduct(item.Product));
        var checkoutRule = await db.CheckoutRules.FindAsync([1], ct) ?? new CheckoutRule();
        var order = new Order
        {
            CustomerId = command.CustomerId,
            Address = command.Address,
            StoreId = command.StoreId,
            ScheduledFor = command.ScheduledFor,
            DeliveryCharge = checkoutRule.FreeDeliveryMinimum > 0 && validated.Sum(item => item.Price * item.Quantity) >= checkoutRule.FreeDeliveryMinimum ? 0 : checkoutRule.DeliveryCharge,
            HandlingCharge = checkoutRule.HandlingCharge,
            DistanceKm = command.DistanceKm,
            RiderRatePerKm = checkoutRule.RiderRatePerKm,
            RiderPay = decimal.Round(command.DistanceKm * checkoutRule.RiderRatePerKm, 2, MidpointRounding.AwayFromZero),
            RequiresOpenBoxDelivery = requiresOpenBoxDelivery,
            DeliveryOtp = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString(),
            PaymentMethod = command.PaymentMethod,
            IdempotencyKey = command.IdempotencyKey
        };
        foreach (var (product, stock, storeStock, quantity, price) in validated)
        {
            if (storeStock is not null) { storeStock.Available -= quantity; storeStock.Reserved += quantity; storeStock.Version++; }
            else if (stock is not null) { stock.Available -= quantity; stock.Reserved += quantity; stock.Version++; }
            order.Lines.Add(new OrderLine { OrderId = order.Id, ProductId = product.Id, ProductName = product.Name,
                Quantity = quantity, UnitPrice = price });
            order.Total += price * quantity;
        }
        if (!string.IsNullOrWhiteSpace(command.CouponCode))
        {
            var coupon = await db.Coupons.SingleOrDefaultAsync(item => item.Code == command.CouponCode.Trim().ToUpperInvariant() && item.IsActive && item.ExpiresAt > DateTimeOffset.UtcNow, ct)
                ?? throw new ArgumentException("This coupon is invalid or expired.");
            var now = DateTimeOffset.UtcNow;
            var campaign = await db.AdminCampaigns.SingleOrDefaultAsync(item => item.CouponCode == coupon.Code, ct);
            if (campaign is not null && (!campaign.IsActive || campaign.StartsAt > now || campaign.EndsAt <= now)) throw new InvalidOperationException("This campaign is not active right now.");
            if (order.Total < coupon.MinimumOrderValue) throw new ArgumentException($"This coupon requires a minimum order of ₹{coupon.MinimumOrderValue:0.00}.");
            var redemptionCount = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id, ct);
            var customerRedemptionCount = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id && item.CustomerId == command.CustomerId, ct);
            var priorOrders = await db.Orders.AnyAsync(item => item.CustomerId == command.CustomerId && item.Status != OrderStatus.Cancelled, ct);
            var recentOrders = await db.Orders.AnyAsync(item => item.CustomerId == command.CustomerId && item.Status != OrderStatus.Cancelled && item.CreatedAt >= now.AddDays(-30), ct);
            var audience = campaign?.Audience ?? "All";
            var audienceEligible = audience switch
            {
                "All" => true,
                "NewCustomers" => !priorOrders,
                "ReturningCustomers" => priorOrders && recentOrders,
                "InactiveCustomers" => priorOrders && !recentOrders,
                _ => false
            };
            if (coupon.StartsAt > now || (coupon.MaxRedemptions.HasValue && redemptionCount >= coupon.MaxRedemptions.Value) || customerRedemptionCount >= coupon.MaxPerCustomer || (coupon.NewCustomersOnly && priorOrders) || !audienceEligible)
                throw new InvalidOperationException("This offer is no longer available for your account.");
            order.CouponDiscount = Math.Min(coupon.Amount, order.Total);
            order.Total -= order.CouponDiscount;
            db.CouponRedemptions.Add(new CouponRedemption { CouponId = coupon.Id, CustomerId = command.CustomerId, OrderId = order.Id, Discount = order.CouponDiscount });
        }
        order.Total += order.DeliveryCharge + order.HandlingCharge;
        if (command.ScheduledFor is not null && (command.ScheduledFor.Value < DateTimeOffset.UtcNow.AddMinutes(checkoutRule.MinimumScheduleMinutes) || command.ScheduledFor.Value > DateTimeOffset.UtcNow.AddDays(checkoutRule.MaximumScheduleDays) || command.ScheduledFor.Value.Minute % checkoutRule.ScheduleIntervalMinutes != 0 || command.ScheduledFor.Value.Second != 0))
            throw new ArgumentException("Choose a delivery time within the available scheduling window and time slots.");
        if (command.WalletApplied < 0) throw new ArgumentException("Wallet amount cannot be negative.");
        if (command.WalletApplied > 0)
        {
            var wallet = await db.CustomerWallets.FindAsync([command.CustomerId], ct);
            if (wallet is null || wallet.Balance < command.WalletApplied) throw new InvalidOperationException("Wallet balance changed. Refresh before placing your order.");
            order.WalletApplied = Math.Min(command.WalletApplied, order.Total);
            order.Total -= order.WalletApplied;
            wallet.Balance -= order.WalletApplied;
            db.WalletEntries.Add(new WalletEntry { CustomerId = command.CustomerId, OrderId = order.Id, Amount = -order.WalletApplied, Type = "OrderPayment", Description = "Applied to order" });
        }
        if (order.Total == 0) order.PaymentCompleted = true;
        db.Orders.Add(order);
        var cart = await db.Carts.Include(item => item.Lines)
            .SingleOrDefaultAsync(item => item.CustomerId == command.CustomerId, ct);
        if (cart is not null)
        {
            db.CartLines.RemoveRange(cart.Lines);
            cart.UpdatedAt = DateTimeOffset.UtcNow;
        }
        db.Outbox.Add(new OutboxMessage { EventType = "OrderPlaced", Payload = JsonSerializer.Serialize(new { orderId = order.Id, order.Total }) });
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return order;
    }

    private static bool IsOpenBoxProduct(Product product)
    {
        if (product.Category.Contains("electronic", StringComparison.OrdinalIgnoreCase)) return true;
        return new[] { "earbud", "earphone", "headphone", "smartphone", "mobile phone", "phone", "tablet", "laptop" }
            .Any(keyword => product.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Advances orders only through allowed domain transitions.</summary>
public sealed class TransitionOrderHandler(IMintoDbContext db, IOrderStatusNotifier notifier) : IRequestHandler<TransitionOrderCommand, Order>
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.Placed] = [OrderStatus.Picking], [OrderStatus.Picking] = [OrderStatus.Picked],
        [OrderStatus.Picked] = [OrderStatus.Packed], [OrderStatus.Packed] = [OrderStatus.ReadyForPickup],
        [OrderStatus.ReadyForPickup] = [OrderStatus.Assigned], [OrderStatus.Assigned] = [OrderStatus.Accepted],
        [OrderStatus.Accepted] = [OrderStatus.ArrivedAtStore], [OrderStatus.ArrivedAtStore] = [OrderStatus.OutForDelivery],
        [OrderStatus.OutForDelivery] = [OrderStatus.Delivered, OrderStatus.FailedDelivery],
        [OrderStatus.FailedDelivery] = [OrderStatus.ReturningToStore], [OrderStatus.ReturningToStore] = [OrderStatus.ReturnedToStore]
    };

    /// <inheritdoc />
    public async Task<Order> Handle(TransitionOrderCommand command, CancellationToken ct)
    {
        var order = await db.Orders.Include(item => item.Lines).SingleOrDefaultAsync(item => item.Id == command.Id, ct)
            ?? throw new KeyNotFoundException("Order not found");
        if (!Allowed.TryGetValue(order.Status, out var next) || !next.Contains(command.Status))
            throw new InvalidOperationException($"Invalid transition {order.Status} -> {command.Status}");
        if (command.Status == OrderStatus.FailedDelivery && string.IsNullOrWhiteSpace(command.Note))
            throw new InvalidOperationException("Choose a failed-delivery reason before continuing.");
        if (command.Note is { Length: > 500 }) throw new InvalidOperationException("The delivery note is too long.");
        var picking = command.Status is OrderStatus.Picking or OrderStatus.Picked or OrderStatus.Packed or OrderStatus.ReadyForPickup;
        var owner = picking ? order.PickerId : order.RiderId;
        if (owner is not null && owner != command.ActorId)
            throw new UnauthorizedAccessException("Only the assigned staff member can update this order.");
        if (owner is null && command.Status is not (OrderStatus.Picking or OrderStatus.Assigned))
            throw new InvalidOperationException("Order must be assigned before it can be advanced.");
        if (command.Status == OrderStatus.Picked && order.Lines.Any(x => x.PickedQuantity + x.MissingQuantity != x.Quantity))
            throw new InvalidOperationException("Verify each item or report its unavailable quantity before completing picking.");
        if (command.Status == OrderStatus.Packed && string.IsNullOrWhiteSpace(order.PackagesJson))
            throw new InvalidOperationException("Assign every picked item to an identified package before completing packing.");
        if (command.Status == OrderStatus.ReadyForPickup && !await db.QualityChecks.AnyAsync(x => x.OrderId == order.Id && x.FreshnessPassed && x.DamageFree && x.PackingComplete, ct))
            throw new InvalidOperationException("A passed packing quality check is required.");
        if (command.Status == OrderStatus.ReadyForPickup && !await db.PackingReviews.Where(x => x.OrderId == order.Id).OrderByDescending(x => x.ReviewedAt).Select(x => x.Passed).FirstOrDefaultAsync(ct))
            throw new InvalidOperationException("Store supervisor approval is required before handover.");
        if (command.Status == OrderStatus.Delivered && order.PaymentMethod != "COD" && !order.PaymentCompleted)
            throw new InvalidOperationException("Online payment has not been confirmed.");
        if (command.Status == OrderStatus.Delivered && !await db.DeliveryProofs.AnyAsync(x => x.OrderId == order.Id, ct))
            throw new InvalidOperationException("Delivery proof is required.");
        if (command.Status == OrderStatus.Delivered &&
            !await db.DeliveryProofs.AnyAsync(x => x.OrderId == order.Id && x.CustomerOtp == order.DeliveryOtp, ct))
            throw new InvalidOperationException("Verified customer OTP proof is required for delivery.");
        if (command.Status == OrderStatus.Picking) order.PickerId = command.ActorId;
        if (command.Status is OrderStatus.Assigned or OrderStatus.Accepted) order.RiderId = command.ActorId;
        if (command.Status == OrderStatus.OutForDelivery && (string.IsNullOrWhiteSpace(order.PickupCode) || order.PickupCode != command.PickupCode))
            throw new InvalidOperationException("Pickup verification failed");
        if (command.Status == OrderStatus.OutForDelivery && !await db.Handovers.AnyAsync(x => x.OrderId == order.Id && x.RiderId == command.ActorId, ct))
            throw new InvalidOperationException("Picker handover verification is required before leaving the store.");
        if (command.Status == OrderStatus.ReadyForPickup) order.PickupCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString();
        if ((command.Status is OrderStatus.ReadyForPickup or OrderStatus.OutForDelivery) && string.IsNullOrWhiteSpace(order.DeliveryOtp))
            order.DeliveryOtp = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString();
        order.Status = command.Status;
        order.Version++;
        if (command.Status == OrderStatus.Delivered && order.PaymentMethod == "COD") order.PaymentCompleted = true;
        if (command.Status == OrderStatus.Delivered)
        {
            var referral = await db.Referrals.SingleOrDefaultAsync(item => item.ReferredCustomerId == order.CustomerId && item.PointsAwarded == 0 && item.Status == "Pending", ct);
            if (referral is not null)
            {
                var reward = (await db.CheckoutRules.FindAsync([1], ct))?.ReferralWalletCredit ?? 0m;
                if (reward > 0)
                {
                referral.PointsAwarded = 1;
                referral.RewardAmount = reward;
                referral.Status = "Rewarded";
                foreach (var beneficiary in new[] { referral.ReferrerId, referral.ReferredCustomerId! }.Distinct())
                {
                    var wallet = await db.CustomerWallets.FindAsync([beneficiary], ct) ?? new CustomerWallet { CustomerId = beneficiary };
                    wallet.Balance += reward;
                    db.CustomerWallets.Update(wallet);
                    db.WalletEntries.Add(new WalletEntry { CustomerId = beneficiary, OrderId = order.Id, Amount = reward, Type = "ReferralReward", Description = "Referral wallet credit after first delivered order" });
                }
                }
            }
        }
        db.OrderEvents.Add(new OrderEvent { OrderId = order.Id, Status = order.Status.ToString(), ActorId = command.ActorId, Note = command.Note?.Trim() });
        db.Notifications.Add(new Notification { UserId = order.CustomerId, Title = "Order update", Message = $"Your order is now {order.Status}.", Type = "OrderStatus" });
        db.Outbox.Add(new OutboxMessage { EventType = "OrderStatusChanged", Payload = JsonSerializer.Serialize(new { orderId = order.Id, status = order.Status.ToString(), actorId = command.ActorId }) });
        await db.SaveChangesAsync(ct);
        await notifier.NotifyOrderUpdatedAsync(order.Id, order.Status.ToString(), ct);
        return order;
    }
}

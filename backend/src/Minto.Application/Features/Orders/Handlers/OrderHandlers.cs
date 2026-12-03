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
        var requested = command.Lines.GroupBy(line => line.ProductId)
            .Select(group => new CreateOrderItem(group.Key, checked(group.Sum(line => line.Quantity)))).ToList();
        var validated = new List<(Product Product, InventoryItem Stock, int Quantity)>();
        foreach (var line in requested)
        {
            var product = await db.Products.FindAsync([line.ProductId], ct) ?? throw new KeyNotFoundException("Product not found");
            if (!product.IsActive) throw new InvalidOperationException("Product is unavailable");
            var stock = await db.Inventory.SingleOrDefaultAsync(item => item.ProductId == product.Id, ct);
            if (stock is null || stock.Available < line.Quantity) throw new InvalidOperationException($"Insufficient inventory for {product.Name}");
            validated.Add((product, stock, line.Quantity));
        }
        var requiresOpenBoxDelivery = validated.Any(item => IsOpenBoxProduct(item.Product));
        var checkoutRule = await db.CheckoutRules.FindAsync([1], ct) ?? new CheckoutRule();
        var order = new Order
        {
            CustomerId = command.CustomerId,
            Address = command.Address,
            StoreId = command.StoreId,
            ScheduledFor = command.ScheduledFor,
            DeliveryCharge = checkoutRule.FreeDeliveryMinimum > 0 && validated.Sum(item => item.Product.Price * item.Quantity) >= checkoutRule.FreeDeliveryMinimum ? 0 : checkoutRule.DeliveryCharge,
            HandlingCharge = checkoutRule.HandlingCharge,
            RequiresOpenBoxDelivery = requiresOpenBoxDelivery,
            DeliveryOtp = requiresOpenBoxDelivery ? System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString() : null,
            PaymentMethod = command.PaymentMethod,
            IdempotencyKey = command.IdempotencyKey
        };
        foreach (var (product, stock, quantity) in validated)
        {
            stock.Available -= quantity; stock.Reserved += quantity; stock.Version++;
            order.Lines.Add(new OrderLine { OrderId = order.Id, ProductId = product.Id, ProductName = product.Name,
                Quantity = quantity, UnitPrice = product.Price });
            order.Total += product.Price * quantity;
        }
        if (!string.IsNullOrWhiteSpace(command.CouponCode))
        {
            var coupon = await db.Coupons.SingleOrDefaultAsync(item => item.Code == command.CouponCode.Trim().ToUpperInvariant() && item.IsActive && item.ExpiresAt > DateTimeOffset.UtcNow, ct)
                ?? throw new ArgumentException("This coupon is invalid or expired.");
            if (order.Total < coupon.MinimumOrderValue) throw new ArgumentException($"This coupon requires a minimum order of ₹{coupon.MinimumOrderValue:0.00}.");
            var redemptionCount = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id, ct);
            var customerRedemptionCount = await db.CouponRedemptions.CountAsync(item => item.CouponId == coupon.Id && item.CustomerId == command.CustomerId, ct);
            var priorOrders = await db.Orders.AnyAsync(item => item.CustomerId == command.CustomerId, ct);
            if (coupon.StartsAt > DateTimeOffset.UtcNow || (coupon.MaxRedemptions.HasValue && redemptionCount >= coupon.MaxRedemptions.Value) || customerRedemptionCount >= coupon.MaxPerCustomer || (coupon.NewCustomersOnly && priorOrders))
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
        [OrderStatus.Accepted] = [OrderStatus.OutForDelivery], [OrderStatus.OutForDelivery] = [OrderStatus.Delivered]
    };

    /// <inheritdoc />
    public async Task<Order> Handle(TransitionOrderCommand command, CancellationToken ct)
    {
        var order = await db.Orders.Include(item => item.Lines).SingleOrDefaultAsync(item => item.Id == command.Id, ct)
            ?? throw new KeyNotFoundException("Order not found");
        if (!Allowed.TryGetValue(order.Status, out var next) || !next.Contains(command.Status))
            throw new InvalidOperationException($"Invalid transition {order.Status} -> {command.Status}");
        var picking = command.Status is OrderStatus.Picking or OrderStatus.Picked or OrderStatus.Packed or OrderStatus.ReadyForPickup;
        var owner = picking ? order.PickerId : order.RiderId;
        if (owner is not null && owner != command.ActorId)
            throw new UnauthorizedAccessException("Only the assigned staff member can update this order.");
        if (owner is null && command.Status is not (OrderStatus.Picking or OrderStatus.Assigned))
            throw new InvalidOperationException("Order must be assigned before it can be advanced.");
        if (command.Status == OrderStatus.Picked && order.Lines.Any(x => x.PickedQuantity != x.Quantity))
            throw new InvalidOperationException("Verify every order item before completing picking.");
        if (command.Status == OrderStatus.ReadyForPickup && !await db.QualityChecks.AnyAsync(x => x.OrderId == order.Id && x.FreshnessPassed && x.DamageFree && x.PackingComplete, ct))
            throw new InvalidOperationException("A passed packing quality check is required.");
        if (command.Status == OrderStatus.Delivered && order.PaymentMethod != "COD" && !order.PaymentCompleted)
            throw new InvalidOperationException("Online payment has not been confirmed.");
        if (command.Status == OrderStatus.Delivered && !await db.DeliveryProofs.AnyAsync(x => x.OrderId == order.Id, ct))
            throw new InvalidOperationException("Delivery proof is required.");
        if (command.Status == OrderStatus.Delivered && order.RequiresOpenBoxDelivery &&
            !await db.DeliveryProofs.AnyAsync(x => x.OrderId == order.Id && x.CustomerOtp == order.DeliveryOtp, ct))
            throw new InvalidOperationException("Verified customer OTP proof is required for open-box delivery.");
        if (command.Status == OrderStatus.Picking) order.PickerId = command.ActorId;
        if (command.Status is OrderStatus.Assigned or OrderStatus.Accepted) order.RiderId = command.ActorId;
        if (command.Status == OrderStatus.OutForDelivery && (string.IsNullOrWhiteSpace(order.PickupCode) || order.PickupCode != command.PickupCode))
            throw new InvalidOperationException("Pickup verification failed");
        if (command.Status == OrderStatus.ReadyForPickup) order.PickupCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString();
        order.Status = command.Status;
        order.Version++;
        if (command.Status == OrderStatus.Delivered && order.PaymentMethod == "COD") order.PaymentCompleted = true;
        if (command.Status == OrderStatus.Delivered)
        {
            var referral = await db.Referrals.SingleOrDefaultAsync(item => item.ReferredCustomerId == order.CustomerId && item.PointsAwarded == 0, ct);
            if (referral is not null)
            {
                var reward = (await db.CheckoutRules.FindAsync([1], ct))?.ReferralWalletCredit ?? 0m;
                if (reward > 0)
                {
                referral.PointsAwarded = 1;
                referral.RewardAmount = reward;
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
        db.OrderEvents.Add(new OrderEvent { OrderId = order.Id, Status = order.Status.ToString(), ActorId = command.ActorId });
        db.Notifications.Add(new Notification { UserId = order.CustomerId, Title = "Order update", Message = $"Your order is now {order.Status}.", Type = "OrderStatus" });
        db.Outbox.Add(new OutboxMessage { EventType = "OrderStatusChanged", Payload = JsonSerializer.Serialize(new { orderId = order.Id, status = order.Status.ToString(), actorId = command.ActorId }) });
        await db.SaveChangesAsync(ct);
        await notifier.NotifyOrderUpdatedAsync(order.Id, order.Status.ToString(), ct);
        return order;
    }
}

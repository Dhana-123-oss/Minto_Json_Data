using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Minto.Domain;

namespace Minto.Application.Common.Abstractions.Persistence;

/// <summary>Persistence port used by application command handlers.</summary>
public interface IMintoDbContext
{
    DbSet<Product> Products { get; }
    DbSet<StoreBranch> Stores { get; }
    DbSet<StoreProductPrice> StoreProductPrices { get; }
    DbSet<InventoryItem> Inventory { get; }
    DbSet<StoreInventoryItem> StoreInventory { get; }
    DbSet<StoreProductAvailability> StoreProductAvailability { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderLine> OrderLines { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartLine> CartLines { get; }
    DbSet<OutboxMessage> Outbox { get; }
    DbSet<Coupon> Coupons { get; }
    DbSet<CouponRedemption> CouponRedemptions { get; }
    DbSet<AdminCampaign> AdminCampaigns { get; }
    DbSet<CheckoutRule> CheckoutRules { get; }
    DbSet<CustomerWallet> CustomerWallets { get; }
    DbSet<WalletEntry> WalletEntries { get; }
    DbSet<Referral> Referrals { get; }
    DbSet<DeliveryProof> DeliveryProofs { get; }
    DbSet<QualityCheck> QualityChecks { get; }
    DbSet<PackingReview> PackingReviews { get; }
    DbSet<Handover> Handovers { get; }
    DbSet<OrderEvent> OrderEvents { get; }
    DbSet<Notification> Notifications { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

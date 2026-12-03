using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Application.Common.Abstractions.Persistence;

namespace Minto.Infrastructure.Persistence;
public sealed class MintoDbContext(DbContextOptions<MintoDbContext> options) : DbContext(options), IMintoDbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartLine> CartLines => Set<CartLine>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<RiderProfile> Riders => Set<RiderProfile>();
    public DbSet<RiderApplication> RiderApplications => Set<RiderApplication>();
    public DbSet<KycDocument> KycDocuments => Set<KycDocument>();
    public DbSet<ReplacementRequest> Replacements => Set<ReplacementRequest>();
    public DbSet<DeliveryProof> DeliveryProofs => Set<DeliveryProof>();
    public DbSet<OrderLocation> OrderLocations => Set<OrderLocation>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<InventoryBatch> InventoryBatches => Set<InventoryBatch>();
    public DbSet<StaffShift> StaffShifts => Set<StaffShift>();
    public DbSet<CashSettlement> CashSettlements => Set<CashSettlement>();
    public DbSet<RiderGigSlot> RiderGigSlots => Set<RiderGigSlot>();
    public DbSet<RiderGigBooking> RiderGigBookings => Set<RiderGigBooking>();
    public DbSet<RiderOffer> RiderOffers => Set<RiderOffer>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();
    public DbSet<CheckoutRule> CheckoutRules => Set<CheckoutRule>();
    public DbSet<CustomerWallet> CustomerWallets => Set<CustomerWallet>();
    public DbSet<WalletEntry> WalletEntries => Set<WalletEntry>();
    public DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<StoreBranch> Stores => Set<StoreBranch>(); public DbSet<QualityCheck> QualityChecks => Set<QualityCheck>(); public DbSet<Handover> Handovers => Set<Handover>();
    public DbSet<StoreAllocationCode> StoreAllocationCodes => Set<StoreAllocationCode>();
    public DbSet<RiderIssue> RiderIssues => Set<RiderIssue>(); public DbSet<RiderRating> RiderRatings => Set<RiderRating>(); public DbSet<VehicleReminder> VehicleReminders => Set<VehicleReminder>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>(); public DbSet<ProductReview> ProductReviews => Set<ProductReview>(); public DbSet<CustomerSubscription> Subscriptions => Set<CustomerSubscription>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>(); public DbSet<PaymentRecord> Payments => Set<PaymentRecord>(); public DbSet<Referral> Referrals => Set<Referral>(); public DbSet<CustomerPreference> CustomerPreferences => Set<CustomerPreference>(); public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Supplier> Suppliers => Set<Supplier>(); public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>(); public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>(); public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>(); public DbSet<LoginHistory> LoginHistory => Set<LoginHistory>();
    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>(); public DbSet<StaffAssignment> StaffAssignments => Set<StaffAssignment>(); public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>(); public DbSet<PerformanceSnapshot> PerformanceSnapshots => Set<PerformanceSnapshot>(); public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>().HasKey(x => x.Id); b.Entity<Product>().Property(x => x.Price).HasPrecision(12, 2);
        b.Entity<ProductCategory>().HasKey(x => x.Id); b.Entity<ProductCategory>().HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ParentCategoryId).OnDelete(DeleteBehavior.Restrict); b.Entity<ProductCategory>().HasIndex(x => new { x.ParentCategoryId, x.Name }).IsUnique();
        b.Entity<InventoryItem>().HasKey(x => x.ProductId); b.Entity<InventoryItem>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<Order>().HasKey(x => x.Id); b.Entity<Order>().Property(x => x.Version).IsConcurrencyToken(); b.Entity<Order>().HasIndex(x => new { x.CustomerId, x.IdempotencyKey }).IsUnique(); b.Entity<Order>().Property(x => x.Total).HasPrecision(12, 2); b.Entity<Order>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.OrderId);
        b.Entity<OrderLine>().HasKey(x => x.Id); b.Entity<OrderLine>().Property(x => x.UnitPrice).HasPrecision(12, 2);
        b.Entity<Cart>().HasKey(x => x.Id); b.Entity<Cart>().HasIndex(x => x.CustomerId).IsUnique(); b.Entity<Cart>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CartId);
        b.Entity<CartLine>().HasKey(x => x.Id); b.Entity<CartLine>().HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        b.Entity<OutboxMessage>().HasKey(x => x.Id);
        b.Entity<RiderProfile>().HasKey(x => x.Id); b.Entity<RiderProfile>().Property(x => x.AssignmentVersion).IsConcurrencyToken(); b.Entity<KycDocument>().HasKey(x => x.Id); b.Entity<RiderApplication>().HasKey(x => x.RiderId);
        b.Entity<ReplacementRequest>().HasKey(x => x.Id); b.Entity<DeliveryProof>().HasKey(x => x.Id);
        b.Entity<OrderLocation>().HasKey(x => x.Id); b.Entity<Complaint>().HasKey(x => x.Id); b.Entity<Refund>().HasKey(x => x.Id);
        b.Entity<InventoryBatch>().HasKey(x => x.Id); b.Entity<StaffShift>().HasKey(x => x.Id); b.Entity<CashSettlement>().HasKey(x => x.Id); b.Entity<RiderGigSlot>().HasKey(x => x.Id); b.Entity<RiderGigSlot>().Property(x => x.Incentive).HasPrecision(12, 2); b.Entity<RiderGigSlot>().Property(x => x.ExtraCharge).HasPrecision(12, 2); b.Entity<RiderGigBooking>().HasKey(x => x.Id); b.Entity<RiderGigBooking>().HasIndex(x => new { x.RiderId, x.GigSlotId }).IsUnique(); b.Entity<RiderOffer>().HasKey(x => x.Id);
        b.Entity<Coupon>().HasKey(x => x.Id); b.Entity<Coupon>().HasIndex(x => x.Code).IsUnique(); b.Entity<CouponRedemption>().HasKey(x => x.Id); b.Entity<CouponRedemption>().HasIndex(x => new { x.CouponId, x.OrderId }).IsUnique(); b.Entity<CouponRedemption>().HasIndex(x => new { x.CouponId, x.CustomerId }); b.Entity<CheckoutRule>().HasKey(x => x.Id); b.Entity<CustomerWallet>().HasKey(x => x.CustomerId); b.Entity<CustomerWallet>().Property(x => x.Balance).HasPrecision(12, 2).IsConcurrencyToken(); b.Entity<WalletEntry>().HasKey(x => x.Id); b.Entity<WalletEntry>().Property(x => x.Amount).HasPrecision(12, 2); b.Entity<Order>().Property(x => x.DeliveryCharge).HasPrecision(12, 2); b.Entity<Order>().Property(x => x.HandlingCharge).HasPrecision(12, 2); b.Entity<Order>().Property(x => x.CouponDiscount).HasPrecision(12, 2); b.Entity<Order>().Property(x => x.WalletApplied).HasPrecision(12, 2); b.Entity<Referral>().Property(x => x.RewardAmount).HasPrecision(12, 2);
        b.Entity<LoyaltyAccount>().HasKey(x => x.CustomerId); b.Entity<PushSubscription>().HasKey(x => x.Id); b.Entity<AuditEntry>().HasKey(x => x.Id);
        b.Entity<StoreBranch>().HasKey(x => x.Id); b.Entity<StoreAllocationCode>().HasKey(x => x.Id); b.Entity<StoreAllocationCode>().Property(x => x.Version).IsConcurrencyToken(); b.Entity<StoreAllocationCode>().HasIndex(x => new { x.StoreId, x.TokenHash }).IsUnique(); b.Entity<QualityCheck>().HasKey(x => x.Id); b.Entity<Handover>().HasKey(x => x.Id); b.Entity<Handover>().HasIndex(x => x.OrderId).IsUnique(); b.Entity<RiderIssue>().HasKey(x => x.Id); b.Entity<RiderRating>().HasKey(x => x.Id); b.Entity<VehicleReminder>().HasKey(x => x.Id);
        b.Entity<CustomerAddress>().HasKey(x => x.Id); b.Entity<ProductReview>().HasKey(x => x.Id); b.Entity<CustomerSubscription>().HasKey(x => x.Id); b.Entity<SupportMessage>().HasKey(x => x.Id); b.Entity<PaymentRecord>().HasKey(x => x.Id); b.Entity<Referral>().HasKey(x => x.Id); b.Entity<CustomerPreference>().HasKey(x => x.CustomerId); b.Entity<WishlistItem>().HasKey(x => x.Id);
        b.Entity<Supplier>().HasKey(x => x.Id); b.Entity<PurchaseOrder>().HasKey(x => x.Id); b.Entity<PurchaseOrder>().HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseOrderId); b.Entity<PurchaseOrderLine>().HasKey(x => x.Id); b.Entity<StockTransfer>().HasKey(x => x.Id); b.Entity<LoginHistory>().HasKey(x => x.Id);
        b.Entity<OrderEvent>().HasKey(x => x.Id); b.Entity<StaffAssignment>().HasKey(x => x.Id); b.Entity<LeaveRequest>().HasKey(x => x.Id); b.Entity<PerformanceSnapshot>().HasKey(x => x.Id); b.Entity<Notification>().HasKey(x => x.Id);
        b.Entity<OtpChallenge>().HasKey(x => x.Id);
        b.Entity<CustomerAccount>().HasKey(x => x.Id); b.Entity<CustomerAccount>().HasIndex(x => x.Phone).IsUnique();
    }
}

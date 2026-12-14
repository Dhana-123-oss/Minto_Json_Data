using Microsoft.EntityFrameworkCore;
using Minto.Domain;

namespace Minto.Infrastructure.Persistence;
public static class Seed
{
    public static async Task SeedAsync(MintoDbContext db)
    {
        await SeedOperationalPermissions(db);
        await EnsureProductCategories(db);
        if (await db.Products.AnyAsync())
        {
            var seededRider = await db.Riders.FindAsync(["rider-1"]);
            if (seededRider is not null)
            {
                seededRider.KycStatus = ReviewStatus.Approved;
                seededRider.KycReviewedAt ??= DateTimeOffset.UtcNow;
                seededRider.KycReviewedBy ??= "development-seed";
                await db.SaveChangesAsync();
            }
            await SeedRiderScheduling(db);
            return;
        }
        var items = new[]
        {
            (Guid.Parse("f0000000-0000-4000-8000-000000000001"), "Tomato", "Fresh produce", 20m, 40),
            (Guid.Parse("f0000000-0000-4000-8000-000000000002"), "Onion", "Fresh produce", 28m, 40),
            (Guid.Parse("f0000000-0000-4000-8000-000000000003"), "Aavin Milk", "Dairy", 28m, 25),
            (Guid.Parse("f0000000-0000-4000-8000-000000000004"), "Potato", "Fresh produce", 24m, 35),
            (Guid.Parse("f0000000-0000-4000-8000-000000000005"), "Carrot", "Fresh produce", 32m, 30),
            (Guid.Parse("f0000000-0000-4000-8000-000000000006"), "Banana", "Fruits", 40m, 35),
            (Guid.Parse("f0000000-0000-4000-8000-000000000007"), "Bread", "Bakery", 30m, 20)
        };
        foreach (var x in items) { var p = new Product { Id = x.Item1, Name = x.Item2, Category = x.Item3, Price = x.Item4, IsActive = true }; db.Products.Add(p); await db.SaveChangesAsync(); db.Inventory.Add(new InventoryItem { ProductId = p.Id, Available = x.Item5, Reserved = 0 }); }
        await EnsureProductCategories(db);
        db.Stores.Add(new StoreBranch { Id = Guid.Parse("f0000000-0000-4000-8000-000000000008"), Name = "Minto Fresh Hub", Address = "Aruppukkottai Main Road", Latitude = 9.512m, Longitude = 78.096m, OpensAt = new TimeOnly(7, 0), ClosesAt = new TimeOnly(22, 0), DeliveryRadiusKm = 5 });
        db.Riders.Add(new RiderProfile { Id = "rider-1", Name = "Minto Rider", Phone = "9876543210", Vehicle = "Bike", KycStatus = ReviewStatus.Approved, KycReviewedAt = DateTimeOffset.UtcNow, KycReviewedBy = "development-seed" });
        await db.SaveChangesAsync();
        await SeedRiderScheduling(db);
    }
    private static async Task SeedOperationalPermissions(MintoDbContext db)
    {
        var defaults = new[]
        {
            ("Manager", "orders.read"), ("Manager", "orders.manage"), ("Manager", "stores.read"), ("Manager", "stores.manage"),
            ("Manager", "catalog.read"), ("Manager", "catalog.manage"), ("Manager", "staff.read"), ("Manager", "staff.manage"),
            ("Manager", "finance.read"), ("Manager", "finance.manage"), ("Manager", "marketing.read"), ("Manager", "marketing.manage"),
            ("Manager", "analytics.read"), ("Manager", "access.manage"), ("Manager", "configuration.manage"),
            ("Picker", "orders.read"), ("Picker", "orders.manage"), ("Picker", "stores.read"), ("Picker", "catalog.read"),
            ("Picker", "staff.read"), ("Picker", "staff.manage")
        };
        foreach (var (role, permission) in defaults)
        {
            if (!await db.RolePermissionGrants.AnyAsync(x => x.Role == role && x.Permission == permission))
                db.RolePermissionGrants.Add(new RolePermissionGrant { Role = role, Permission = permission, Enabled = true });
        }
        await db.SaveChangesAsync();
    }
    private static async Task EnsureProductCategories(MintoDbContext db)
    {
        var names = await db.Products.Select(x => x.Category).Distinct().ToListAsync();
        foreach (var name in names.Where(name => !string.IsNullOrWhiteSpace(name)))
            if (!await db.ProductCategories.AnyAsync(x => x.Name == name && x.ParentCategoryId == null)) db.ProductCategories.Add(new ProductCategory { Name = name });
        if (names.Count > 0) await db.SaveChangesAsync();
    }
    private static async Task SeedRiderScheduling(MintoDbContext db)
    {
        if (!await db.RiderGigSlots.AnyAsync())
        {
            var tomorrow = DateTimeOffset.UtcNow.Date.AddDays(1);
            db.RiderGigSlots.AddRange(
                new RiderGigSlot { Title = "Lunch Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(11), EndsAt = tomorrow.AddHours(13), MinimumHourlyPay = 44, MaximumHourlyPay = 62, Note = "Free Gig: No minimum login hours required" },
                new RiderGigSlot { Title = "Lunch Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(13), EndsAt = tomorrow.AddHours(15), MinimumHourlyPay = 42, MaximumHourlyPay = 58 },
                new RiderGigSlot { Title = "Evening Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(15), EndsAt = tomorrow.AddHours(17), MinimumHourlyPay = 44, MaximumHourlyPay = 62 },
                new RiderGigSlot { Title = "Evening Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(17), EndsAt = tomorrow.AddHours(19), MinimumHourlyPay = 44, MaximumHourlyPay = 62 },
                new RiderGigSlot { Title = "Night Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(19), EndsAt = tomorrow.AddHours(21), MinimumHourlyPay = 44, MaximumHourlyPay = 62 },
                new RiderGigSlot { Title = "Night Gigs", Area = "Aruppukkottai", StartsAt = tomorrow.AddHours(21), EndsAt = tomorrow.AddHours(23), MinimumHourlyPay = 44, MaximumHourlyPay = 62 });
        }
        if (!await db.RiderOffers.AnyAsync())
        {
            var start = DateTimeOffset.UtcNow.Date; var end = start.AddDays(7);
            db.RiderOffers.AddRange(
                new RiderOffer { Title = "No Lockin Special", Detail = "Complete deliveries and earn tiered incentives. Maximum extra ₹165. One order denial, one cancellation and five incomplete gigs maximum.", Reward = 165, StartsAt = start, EndsAt = end, OfferType = "NoLockin" },
                new RiderOffer { Title = "Afternoon | Part Time", Detail = "₹12 extra per order from 12pm to 4pm. Compulsory login: 2 hours 30 minutes.", Reward = 12, StartsAt = start, EndsAt = end, OfferType = "PartTime" });
        }
        await db.SaveChangesAsync();
    }
}

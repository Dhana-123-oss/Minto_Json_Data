using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000400_AddAdminMediaAndReferralStatus")]
public sealed class AddAdminMediaAndReferralStatus : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable(name: "ProductImages", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            ProductId = table.Column<Guid>(type: "uuid", nullable: false),
            Url = table.Column<string>(type: "text", nullable: false),
            AltText = table.Column<string>(type: "text", nullable: true),
            SortOrder = table.Column<int>(type: "integer", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_ProductImages", x => x.Id));
        m.CreateIndex("IX_ProductImages_ProductId_SortOrder", "ProductImages", new[] { "ProductId", "SortOrder" });
        m.CreateTable(name: "MarketingBanners", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            Title = table.Column<string>(type: "text", nullable: false),
            ImageUrl = table.Column<string>(type: "text", nullable: false),
            AltText = table.Column<string>(type: "text", nullable: true),
            TargetUrl = table.Column<string>(type: "text", nullable: true),
            Placement = table.Column<string>(type: "text", nullable: false),
            StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            IsActive = table.Column<bool>(type: "boolean", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_MarketingBanners", x => x.Id));
        m.CreateIndex("IX_MarketingBanners_Placement_IsActive_StartsAt_EndsAt", "MarketingBanners", new[] { "Placement", "IsActive", "StartsAt", "EndsAt" });
        m.AddColumn<string>(name: "Status", table: "Referrals", type: "text", nullable: false, defaultValue: "Pending");
        m.AddColumn<Guid>(name: "AdminRequestId", table: "WalletEntries", type: "uuid", nullable: true);
        m.CreateIndex(name: "IX_WalletEntries_AdminRequestId", table: "WalletEntries", column: "AdminRequestId", unique: true, filter: "\"AdminRequestId\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("Status", "Referrals");
        m.DropIndex(name: "IX_WalletEntries_AdminRequestId", table: "WalletEntries");
        m.DropColumn("AdminRequestId", "WalletEntries");
        m.DropTable("ProductImages");
        m.DropTable("MarketingBanners");
    }
}

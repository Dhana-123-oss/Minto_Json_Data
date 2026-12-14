using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000500_AddCentralAdminWorkflows")]
public sealed class AddCentralAdminWorkflows : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("SkuCode", "Products", type: "text", nullable: true);
        m.CreateIndex("IX_Products_SkuCode", "Products", "SkuCode", unique: true, filter: "\"SkuCode\" IS NOT NULL");
        m.AddColumn<bool>("IsDarkStore", "Stores", type: "boolean", nullable: false, defaultValue: false);
        m.AddColumn<string>("City", "Stores", type: "text", nullable: true);
        m.AddColumn<string>("Zone", "Stores", type: "text", nullable: true);
        m.CreateTable("AdminCampaigns", columns: table => new { Id = table.Column<Guid>(type: "uuid", nullable: false), Name = table.Column<string>(type: "text", nullable: false), Description = table.Column<string>(type: "text", nullable: true), StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false), EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false), IsActive = table.Column<bool>(type: "boolean", nullable: false), CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false) }, constraints: table => table.PrimaryKey("PK_AdminCampaigns", x => x.Id));
        m.CreateTable("AdminPayouts", columns: table => new { Id = table.Column<Guid>(type: "uuid", nullable: false), PayeeType = table.Column<string>(type: "text", nullable: false), PayeeId = table.Column<string>(type: "text", nullable: false), Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false), Status = table.Column<string>(type: "text", nullable: false), ProviderReference = table.Column<string>(type: "text", nullable: true), Note = table.Column<string>(type: "text", nullable: true), CreatedBy = table.Column<string>(type: "text", nullable: false), CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false), ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true) }, constraints: table => table.PrimaryKey("PK_AdminPayouts", x => x.Id));
        m.CreateIndex("IX_AdminPayouts_PayeeType_PayeeId_Status", "AdminPayouts", new[] { "PayeeType", "PayeeId", "Status" });
        m.CreateTable("RolePermissionGrants", columns: table => new { Id = table.Column<Guid>(type: "uuid", nullable: false), Role = table.Column<string>(type: "text", nullable: false), Permission = table.Column<string>(type: "text", nullable: false), Enabled = table.Column<bool>(type: "boolean", nullable: false), UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false) }, constraints: table => table.PrimaryKey("PK_RolePermissionGrants", x => x.Id));
        m.CreateIndex("IX_RolePermissionGrants_Role_Permission", "RolePermissionGrants", new[] { "Role", "Permission" }, unique: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("RolePermissionGrants"); m.DropTable("AdminPayouts"); m.DropTable("AdminCampaigns");
        m.DropIndex("IX_Products_SkuCode", "Products"); m.DropColumn("SkuCode", "Products");
        m.DropColumn("IsDarkStore", "Stores"); m.DropColumn("City", "Stores"); m.DropColumn("Zone", "Stores");
    }
}

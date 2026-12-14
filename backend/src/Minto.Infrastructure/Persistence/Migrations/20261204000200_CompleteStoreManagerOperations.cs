using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000200_CompleteStoreManagerOperations")]
public sealed class CompleteStoreManagerOperations : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable(name: "StoreInventory", columns: table => new
        {
            ProductId = table.Column<Guid>(type: "uuid", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: false),
            Available = table.Column<int>(type: "integer", nullable: false),
            Reserved = table.Column<int>(type: "integer", nullable: false),
            Version = table.Column<long>(type: "bigint", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_StoreInventory", x => new { x.ProductId, x.StoreId }));
        m.CreateTable(name: "StoreProductAvailability", columns: table => new
        {
            ProductId = table.Column<Guid>(type: "uuid", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: false),
            Available = table.Column<bool>(type: "boolean", nullable: false),
            UpdatedBy = table.Column<string>(type: "text", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_StoreProductAvailability", x => new { x.ProductId, x.StoreId }));
        m.CreateTable(name: "StockMovements", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            ProductId = table.Column<Guid>(type: "uuid", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: false),
            Type = table.Column<string>(type: "text", nullable: false),
            QuantityDelta = table.Column<int>(type: "integer", nullable: false),
            Reason = table.Column<string>(type: "text", nullable: false),
            ActorId = table.Column<string>(type: "text", nullable: false),
            Reference = table.Column<string>(type: "text", nullable: true),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_StockMovements", x => x.Id));
        m.CreateIndex(name: "IX_StockMovements_StoreId_CreatedAt", table: "StockMovements", columns: new[] { "StoreId", "CreatedAt" });
        m.CreateTable(name: "PackingReviews", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            OrderId = table.Column<Guid>(type: "uuid", nullable: false),
            ReviewerId = table.Column<string>(type: "text", nullable: false),
            Passed = table.Column<bool>(type: "boolean", nullable: false),
            Note = table.Column<string>(type: "text", nullable: false),
            ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_PackingReviews", x => x.Id));
        m.CreateTable(name: "StaffMembers", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            UserId = table.Column<string>(type: "text", nullable: false),
            Name = table.Column<string>(type: "text", nullable: false),
            Email = table.Column<string>(type: "text", nullable: false),
            Role = table.Column<string>(type: "text", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: false),
            Active = table.Column<bool>(type: "boolean", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_StaffMembers", x => x.Id));
        m.CreateIndex(name: "IX_StaffMembers_StoreId_UserId", table: "StaffMembers", columns: new[] { "StoreId", "UserId" }, unique: true);
        m.AddColumn<int>(name: "ReceivedQuantity", table: "PurchaseOrderLines", type: "integer", nullable: false, defaultValue: 0);
        m.AddColumn<string>(name: "CancellationReason", table: "Orders", type: "text", nullable: true);
        m.AddColumn<string>(name: "CancelledBy", table: "Orders", type: "text", nullable: true);
        m.AddColumn<DateTimeOffset>(name: "CancelledAt", table: "Orders", type: "timestamp with time zone", nullable: true);
        m.AddColumn<string>(name: "StoreId", table: "Riders", type: "text", nullable: true);
        m.AddColumn<string>(name: "RequestedBy", table: "StockTransfers", type: "text", nullable: true);
        m.AddColumn<string>(name: "DispatchedBy", table: "StockTransfers", type: "text", nullable: true);
        m.AddColumn<string>(name: "ReceivedBy", table: "StockTransfers", type: "text", nullable: true);
        m.AddColumn<DateTimeOffset>(name: "DispatchedAt", table: "StockTransfers", type: "timestamp with time zone", nullable: true);
        m.AddColumn<DateTimeOffset>(name: "ReceivedAt", table: "StockTransfers", type: "timestamp with time zone", nullable: true);
        m.Sql("WITH ranked_stores AS (SELECT \"Id\"::text AS store_id, row_number() OVER (ORDER BY \"Id\") AS store_rank, count(*) OVER () AS store_count FROM \"Stores\") INSERT INTO \"StoreInventory\" (\"ProductId\", \"StoreId\", \"Available\", \"Reserved\", \"Version\") SELECT i.\"ProductId\", s.store_id, CASE WHEN EXISTS (SELECT 1 FROM \"InventoryBatches\" b WHERE b.\"ProductId\" = i.\"ProductId\") THEN COALESCE((SELECT SUM(b.\"Quantity\") FROM \"InventoryBatches\" b WHERE b.\"ProductId\" = i.\"ProductId\" AND b.\"StoreId\" = s.store_id), 0)::integer ELSE (i.\"Available\" / s.store_count + CASE WHEN s.store_rank <= i.\"Available\" % s.store_count THEN 1 ELSE 0 END)::integer END, (i.\"Reserved\" / s.store_count + CASE WHEN s.store_rank <= i.\"Reserved\" % s.store_count THEN 1 ELSE 0 END)::integer, 0 FROM \"Inventory\" i CROSS JOIN ranked_stores s ON CONFLICT DO NOTHING;");
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("ReceivedQuantity", "PurchaseOrderLines");
        m.DropColumn("CancellationReason", "Orders"); m.DropColumn("CancelledBy", "Orders"); m.DropColumn("CancelledAt", "Orders");
        m.DropColumn("StoreId", "Riders");
        m.DropColumn("RequestedBy", "StockTransfers"); m.DropColumn("DispatchedBy", "StockTransfers"); m.DropColumn("ReceivedBy", "StockTransfers"); m.DropColumn("DispatchedAt", "StockTransfers"); m.DropColumn("ReceivedAt", "StockTransfers");
        m.DropTable("StaffMembers"); m.DropTable("PackingReviews"); m.DropTable("StockMovements"); m.DropTable("StoreProductAvailability"); m.DropTable("StoreInventory");
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261203000300_AddPickerInventoryWorkflow")]
public sealed class AddPickerInventoryWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductStoreLocations",
            columns: table => new
            {
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                StoreId = table.Column<string>(type: "text", nullable: false),
                Shelf = table.Column<string>(type: "text", nullable: false),
                Rack = table.Column<string>(type: "text", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ProductStoreLocations", x => new { x.ProductId, x.StoreId }));

        migrationBuilder.CreateTable(
            name: "PickerOutOfStockReports",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                OrderLineId = table.Column<Guid>(type: "uuid", nullable: false),
                PickerId = table.Column<string>(type: "text", nullable: false),
                StoreId = table.Column<string>(type: "text", nullable: false),
                MissingQuantity = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "text", nullable: true),
                ReportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_PickerOutOfStockReports", x => x.Id));
        migrationBuilder.CreateIndex(name: "IX_PickerOutOfStockReports_StoreId_ReportedAt", table: "PickerOutOfStockReports", columns: new[] { "StoreId", "ReportedAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ProductStoreLocations");
        migrationBuilder.DropTable(name: "PickerOutOfStockReports");
    }
}

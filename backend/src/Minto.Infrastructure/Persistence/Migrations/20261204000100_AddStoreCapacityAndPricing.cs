using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000100_AddStoreCapacityAndPricing")]
public sealed class AddStoreCapacityAndPricing : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(name: "OrderCapacity", table: "Stores", type: "integer", nullable: false, defaultValue: 20);
        migrationBuilder.CreateTable(
            name: "StoreProductPrices",
            columns: table => new
            {
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                StoreId = table.Column<string>(type: "text", nullable: false),
                Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                Reason = table.Column<string>(type: "text", nullable: false),
                AuthorizedBy = table.Column<string>(type: "text", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_StoreProductPrices", x => new { x.ProductId, x.StoreId }));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StoreProductPrices");
        migrationBuilder.DropColumn(name: "OrderCapacity", table: "Stores");
    }
}

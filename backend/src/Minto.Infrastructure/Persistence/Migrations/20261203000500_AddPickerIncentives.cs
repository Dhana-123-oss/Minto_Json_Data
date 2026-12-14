using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261203000500_AddPickerIncentives")]
public sealed class AddPickerIncentives : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PickerIncentives",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PickerId = table.Column<string>(type: "text", nullable: false),
                Period = table.Column<DateOnly>(type: "date", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                Note = table.Column<string>(type: "text", nullable: true),
                ConfiguredBy = table.Column<string>(type: "text", nullable: false),
                ConfiguredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_PickerIncentives", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_PickerIncentives_PickerId_Period",
            table: "PickerIncentives",
            columns: new[] { "PickerId", "Period" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "PickerIncentives");
}

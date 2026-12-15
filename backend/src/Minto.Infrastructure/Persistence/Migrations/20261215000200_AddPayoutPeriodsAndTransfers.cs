using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261215000200_AddPayoutPeriodsAndTransfers")]
public sealed class AddPayoutPeriodsAndTransfers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "ProviderTransferReference", table: "AdminPayouts", type: "text", nullable: true);
        migrationBuilder.AddColumn<string>(name: "PeriodType", table: "AdminPayouts", type: "text", nullable: true);
        migrationBuilder.AddColumn<DateOnly>(name: "PeriodStart", table: "AdminPayouts", type: "date", nullable: true);
        migrationBuilder.AddColumn<DateOnly>(name: "PeriodEnd", table: "AdminPayouts", type: "date", nullable: true);
        migrationBuilder.CreateIndex(name: "IX_AdminPayouts_RiderPeriod", table: "AdminPayouts", columns: new[] { "PayeeType", "RecipientId", "PeriodType", "PeriodStart" }, unique: true, filter: "\"PeriodType\" IS NOT NULL AND \"PeriodStart\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_AdminPayouts_RiderPeriod", table: "AdminPayouts");
        migrationBuilder.DropColumn(name: "ProviderTransferReference", table: "AdminPayouts");
        migrationBuilder.DropColumn(name: "PeriodType", table: "AdminPayouts");
        migrationBuilder.DropColumn(name: "PeriodStart", table: "AdminPayouts");
        migrationBuilder.DropColumn(name: "PeriodEnd", table: "AdminPayouts");
    }
}

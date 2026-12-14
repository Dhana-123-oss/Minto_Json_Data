using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001000_AddProviderEventOrdering")]
public sealed class AddProviderEventOrdering : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<DateTimeOffset>("ProviderEventCreatedAt", "Refunds", type: "timestamp with time zone", nullable: true);
        m.AddColumn<DateTimeOffset>("ProviderEventCreatedAt", "AdminPayouts", type: "timestamp with time zone", nullable: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("ProviderEventCreatedAt", "Refunds");
        m.DropColumn("ProviderEventCreatedAt", "AdminPayouts");
    }
}

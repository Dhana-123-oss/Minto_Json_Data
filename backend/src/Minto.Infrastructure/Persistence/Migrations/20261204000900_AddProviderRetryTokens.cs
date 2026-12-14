using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000900_AddProviderRetryTokens")]
public sealed class AddProviderRetryTokens : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<Guid>("ProviderAttemptId", "Refunds", type: "uuid", nullable: true);
        m.AddColumn<Guid>("ProviderAttemptId", "AdminPayouts", type: "uuid", nullable: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("ProviderAttemptId", "Refunds");
        m.DropColumn("ProviderAttemptId", "AdminPayouts");
    }
}

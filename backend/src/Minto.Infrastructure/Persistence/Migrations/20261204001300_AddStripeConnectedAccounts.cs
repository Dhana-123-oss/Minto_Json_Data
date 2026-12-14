using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001300_AddStripeConnectedAccounts")]
public sealed class AddStripeConnectedAccounts : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("RecipientId", "AdminPayouts", type: "text", nullable: true);
        m.CreateTable("StripeConnectedAccounts", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            PayeeType = table.Column<string>(type: "text", nullable: false),
            PayeeId = table.Column<string>(type: "text", nullable: false),
            StripeAccountId = table.Column<string>(type: "text", nullable: false),
            DetailsSubmitted = table.Column<bool>(type: "boolean", nullable: false),
            PayoutsEnabled = table.Column<bool>(type: "boolean", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_StripeConnectedAccounts", x => x.Id));
        m.CreateIndex("IX_StripeConnectedAccounts_PayeeType_PayeeId", "StripeConnectedAccounts", new[] { "PayeeType", "PayeeId" }, unique: true);
        m.CreateIndex("IX_StripeConnectedAccounts_StripeAccountId", "StripeConnectedAccounts", "StripeAccountId", unique: true);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("StripeConnectedAccounts");
        m.DropColumn("RecipientId", "AdminPayouts");
    }
}

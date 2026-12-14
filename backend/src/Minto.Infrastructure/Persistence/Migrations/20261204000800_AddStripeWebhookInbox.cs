using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000800_AddStripeWebhookInbox")]
public sealed class AddStripeWebhookInbox : Migration
{
    protected override void Up(MigrationBuilder m) => m.CreateTable("StripeWebhookEvents", columns: table => new
    {
        EventId = table.Column<string>(type: "text", nullable: false),
        EventType = table.Column<string>(type: "text", nullable: false),
        ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
    }, constraints: table => table.PrimaryKey("PK_StripeWebhookEvents", x => x.EventId));

    protected override void Down(MigrationBuilder m) => m.DropTable("StripeWebhookEvents");
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000700_AddRefundProviderState")]
public sealed class AddRefundProviderState : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("ProviderRefundId", "Refunds", type: "text", nullable: true);
        m.AddColumn<string>("ProviderStatus", "Refunds", type: "text", nullable: true);
        m.CreateIndex("IX_Refunds_ProviderRefundId", "Refunds", "ProviderRefundId", unique: true, filter: "\"ProviderRefundId\" IS NOT NULL");
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropIndex("IX_Refunds_ProviderRefundId", "Refunds");
        m.DropColumn("ProviderRefundId", "Refunds");
        m.DropColumn("ProviderStatus", "Refunds");
    }
}

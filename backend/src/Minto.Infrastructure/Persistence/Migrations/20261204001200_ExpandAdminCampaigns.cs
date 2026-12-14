using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001200_ExpandAdminCampaigns")]
public sealed class ExpandAdminCampaigns : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("Audience", "AdminCampaigns", type: "text", nullable: false, defaultValue: "All");
        m.AddColumn<decimal>("Budget", "AdminCampaigns", type: "numeric(12,2)", precision: 12, scale: 2, nullable: true);
        m.AddColumn<string>("CouponCode", "AdminCampaigns", type: "text", nullable: true);
        m.CreateIndex("IX_AdminCampaigns_CouponCode", "AdminCampaigns", "CouponCode", unique: true);
    }
    protected override void Down(MigrationBuilder m)
    {
        m.DropIndex("IX_AdminCampaigns_CouponCode", "AdminCampaigns");
        m.DropColumn("Audience", "AdminCampaigns");
        m.DropColumn("Budget", "AdminCampaigns");
        m.DropColumn("CouponCode", "AdminCampaigns");
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261214000100_AddRiderDistancePay")]
public sealed class AddRiderDistancePay : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<decimal>("DistanceKm", "Orders", type: "numeric(10,3)", precision: 10, scale: 3, nullable: false, defaultValue: 0m);
        m.AddColumn<decimal>("RiderRatePerKm", "Orders", type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m);
        m.AddColumn<decimal>("RiderPay", "Orders", type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 0m);
        m.AddColumn<decimal>("RiderRatePerKm", "CheckoutRules", type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValue: 11m);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropColumn("DistanceKm", "Orders");
        m.DropColumn("RiderRatePerKm", "Orders");
        m.DropColumn("RiderPay", "Orders");
        m.DropColumn("RiderRatePerKm", "CheckoutRules");
    }
}

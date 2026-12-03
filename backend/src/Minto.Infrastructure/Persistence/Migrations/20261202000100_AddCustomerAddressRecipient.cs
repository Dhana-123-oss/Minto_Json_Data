using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261202000100_AddCustomerAddressRecipient")]
public sealed class AddCustomerAddressRecipient : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "ReceiverName", table: "CustomerAddresses", type: "text", nullable: true);
        migrationBuilder.AddColumn<string>(name: "ReceiverPhone", table: "CustomerAddresses", type: "text", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ReceiverName", table: "CustomerAddresses");
        migrationBuilder.DropColumn(name: "ReceiverPhone", table: "CustomerAddresses");
    }
}

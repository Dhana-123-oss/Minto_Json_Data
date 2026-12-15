using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261215000300_AddStaffPhoneForOtp")]
public sealed class AddStaffPhoneForOtp : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.AddColumn<string>("Phone", "IdentityAccounts", type: "text", nullable: true);
        m.CreateIndex("IX_IdentityAccounts_Phone", "IdentityAccounts", "Phone", unique: true, filter: "\"Phone\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropIndex("IX_IdentityAccounts_Phone", "IdentityAccounts");
        m.DropColumn("Phone", "IdentityAccounts");
    }
}

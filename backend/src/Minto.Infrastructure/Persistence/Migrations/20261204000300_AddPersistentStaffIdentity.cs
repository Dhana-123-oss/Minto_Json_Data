using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000300_AddPersistentStaffIdentity")]
public sealed class AddPersistentStaffIdentity : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable(name: "IdentityAccounts", columns: table => new
        {
            Id = table.Column<string>(type: "text", nullable: false),
            Name = table.Column<string>(type: "text", nullable: false),
            Email = table.Column<string>(type: "text", nullable: false),
            PasswordHash = table.Column<string>(type: "text", nullable: false),
            Role = table.Column<string>(type: "text", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: true),
            Active = table.Column<bool>(type: "boolean", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_IdentityAccounts", x => x.Id));
        m.CreateIndex(name: "IX_IdentityAccounts_Email", table: "IdentityAccounts", column: "Email", unique: true);
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("IdentityAccounts");
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261214000200_GrantPickerBranchRead")]
public sealed class GrantPickerBranchRead : Migration
{
    protected override void Up(MigrationBuilder m) => m.Sql("""
        INSERT INTO "RolePermissionGrants" ("Id", "Role", "Permission", "Enabled", "UpdatedAt")
        VALUES ('00000000-0000-0000-0000-000000000206', 'Picker', 'stores.read', TRUE, NOW())
        ON CONFLICT ("Role", "Permission") DO NOTHING;
        """);

    protected override void Down(MigrationBuilder m) => m.Sql("DELETE FROM \"RolePermissionGrants\" WHERE \"Role\" = 'Picker' AND \"Permission\" = 'stores.read' AND \"Id\" = '00000000-0000-0000-0000-000000000206';");
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001400_SeedOperationalRolePermissions")]
public sealed class SeedOperationalRolePermissions : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.Sql("""
            INSERT INTO "RolePermissionGrants" ("Id", "Role", "Permission", "Enabled", "UpdatedAt") VALUES
              ('00000000-0000-0000-0000-000000000101', 'Manager', 'orders.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000102', 'Manager', 'orders.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000103', 'Manager', 'stores.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000104', 'Manager', 'stores.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000105', 'Manager', 'catalog.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000106', 'Manager', 'catalog.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000107', 'Manager', 'staff.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000108', 'Manager', 'staff.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000109', 'Manager', 'finance.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000110', 'Manager', 'finance.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000111', 'Manager', 'marketing.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000112', 'Manager', 'marketing.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000113', 'Manager', 'analytics.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000114', 'Manager', 'access.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000115', 'Manager', 'configuration.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000201', 'Picker', 'orders.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000202', 'Picker', 'orders.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000203', 'Picker', 'catalog.read', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000204', 'Picker', 'staff.manage', TRUE, NOW()),
              ('00000000-0000-0000-0000-000000000205', 'Picker', 'staff.read', TRUE, NOW())
            ON CONFLICT ("Role", "Permission") DO NOTHING;
            """);
    }

    protected override void Down(MigrationBuilder m) => m.Sql("DELETE FROM \"RolePermissionGrants\" WHERE \"Id\"::text LIKE '00000000-0000-0000-0000-0000000001%' OR \"Id\"::text LIKE '00000000-0000-0000-0000-0000000002%';");
}

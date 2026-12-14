using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001100_AddAdminGeography")]
public sealed class AddAdminGeography : Migration
{
    protected override void Up(MigrationBuilder m)
    {
        m.CreateTable("Cities", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            Name = table.Column<string>(type: "text", nullable: false),
            Code = table.Column<string>(type: "text", nullable: false),
            TimeZoneId = table.Column<string>(type: "text", nullable: false),
            IsActive = table.Column<bool>(type: "boolean", nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Cities", x => x.Id));
        m.CreateIndex("IX_Cities_Code", "Cities", "Code", unique: true);
        m.CreateTable("ServiceZones", columns: table => new
        {
            Id = table.Column<Guid>(type: "uuid", nullable: false),
            CityId = table.Column<Guid>(type: "uuid", nullable: false),
            Name = table.Column<string>(type: "text", nullable: false),
            StoreId = table.Column<string>(type: "text", nullable: false),
            BoundaryGeoJson = table.Column<string>(type: "text", nullable: false),
            IsActive = table.Column<bool>(type: "boolean", nullable: false),
            UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_ServiceZones", x => x.Id));
        m.CreateIndex("IX_ServiceZones_CityId_Name", "ServiceZones", new[] { "CityId", "Name" }, unique: true);
        m.CreateIndex("IX_ServiceZones_StoreId", "ServiceZones", "StoreId");
    }

    protected override void Down(MigrationBuilder m)
    {
        m.DropTable("ServiceZones");
        m.DropTable("Cities");
    }
}

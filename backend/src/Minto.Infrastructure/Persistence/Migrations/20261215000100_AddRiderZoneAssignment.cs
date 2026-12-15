using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261215000100_AddRiderZoneAssignment")]
public sealed class AddRiderZoneAssignment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "ZoneId", table: "Riders", type: "uuid", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Resolution", table: "RiderIssues", type: "text", nullable: true);
        migrationBuilder.AddColumn<string>(name: "ResolvedBy", table: "RiderIssues", type: "text", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "ResolvedAt", table: "RiderIssues", type: "timestamp with time zone", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ZoneId", table: "Riders");
        migrationBuilder.DropColumn(name: "Resolution", table: "RiderIssues");
        migrationBuilder.DropColumn(name: "ResolvedBy", table: "RiderIssues");
        migrationBuilder.DropColumn(name: "ResolvedAt", table: "RiderIssues");
    }
}

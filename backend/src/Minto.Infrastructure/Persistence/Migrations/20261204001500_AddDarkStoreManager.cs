using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204001500_AddDarkStoreManager")]
public sealed class AddDarkStoreManager : Migration
{
    protected override void Up(MigrationBuilder m) => m.AddColumn<string>("DarkStoreManagerId", "Stores", type: "text", nullable: true);
    protected override void Down(MigrationBuilder m) => m.DropColumn("DarkStoreManagerId", "Stores");
}

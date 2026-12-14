using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Minto.Infrastructure.Persistence;

namespace Minto.Infrastructure.Persistence.Migrations;

[DbContext(typeof(MintoDbContext))]
[Migration("20261204000600_AddProductImageStorageKey")]
public sealed class AddProductImageStorageKey : Migration
{
    protected override void Up(MigrationBuilder m) => m.AddColumn<string>("ObjectKey", "ProductImages", type: "text", nullable: true);
    protected override void Down(MigrationBuilder m) => m.DropColumn("ObjectKey", "ProductImages");
}

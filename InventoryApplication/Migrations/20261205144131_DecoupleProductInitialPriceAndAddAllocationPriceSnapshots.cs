using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class DecoupleProductInitialPriceAndAddAllocationPriceSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products");

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPurchasePrice",
                table: "SaleItemAllocations",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitSalePrice",
                table: "SaleItemAllocations",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "SalePrice",
                table: "Products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItemAllocations_UnitPurchasePrice_NonNegative",
                table: "SaleItemAllocations",
                sql: "\"UnitPurchasePrice\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItemAllocations_UnitSalePrice_NonNegative",
                table: "SaleItemAllocations",
                sql: "\"UnitSalePrice\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products",
                sql: "\"SalePrice\" IS NULL OR \"SalePrice\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItemAllocations_UnitPurchasePrice_NonNegative",
                table: "SaleItemAllocations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItemAllocations_UnitSalePrice_NonNegative",
                table: "SaleItemAllocations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "UnitPurchasePrice",
                table: "SaleItemAllocations");

            migrationBuilder.DropColumn(
                name: "UnitSalePrice",
                table: "SaleItemAllocations");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalePrice",
                table: "Products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products",
                sql: "\"SalePrice\" >= 0");
        }
    }
}

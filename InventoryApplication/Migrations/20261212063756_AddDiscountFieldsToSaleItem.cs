using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscountFieldsToSaleItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItems_SuggestedSalePrice_NonNegative",
                table: "SaleItems");

            migrationBuilder.AlterColumn<decimal>(
                name: "SuggestedSalePrice",
                table: "SaleItems",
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

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "SaleItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercent",
                table: "SaleItems",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItems_DiscountAmount_NonNegative",
                table: "SaleItems",
                sql: "\"DiscountAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItems_DiscountAmount_NotExceedSuggestedPrice",
                table: "SaleItems",
                sql: "\"DiscountAmount\" <= \"SuggestedSalePrice\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItems_DiscountPercent_Range",
                table: "SaleItems",
                sql: "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItems_SuggestedSalePrice_NonNegative",
                table: "SaleItems",
                sql: "\"SuggestedSalePrice\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItems_DiscountAmount_NonNegative",
                table: "SaleItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItems_DiscountAmount_NotExceedSuggestedPrice",
                table: "SaleItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItems_DiscountPercent_Range",
                table: "SaleItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SaleItems_SuggestedSalePrice_NonNegative",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "SaleItems");

            migrationBuilder.DropColumn(
                name: "DiscountPercent",
                table: "SaleItems");

            migrationBuilder.AlterColumn<decimal>(
                name: "SuggestedSalePrice",
                table: "SaleItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SaleItems_SuggestedSalePrice_NonNegative",
                table: "SaleItems",
                sql: "\"SuggestedSalePrice\" IS NULL OR \"SuggestedSalePrice\" >= 0");
        }
    }
}

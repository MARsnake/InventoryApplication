using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseItemDiscountAndGiftFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "PurchaseItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercent",
                table: "PurchaseItems",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsGift",
                table: "PurchaseItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitBasePrice",
                table: "PurchaseItems",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseItems_DiscountAmount_NonNegative",
                table: "PurchaseItems",
                sql: "\"DiscountAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseItems_DiscountAmount_NotExceedBasePrice",
                table: "PurchaseItems",
                sql: "\"DiscountAmount\" <= \"UnitBasePrice\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseItems_DiscountPercent_Range",
                table: "PurchaseItems",
                sql: "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseItems_Gift_ZeroPurchasePrice",
                table: "PurchaseItems",
                sql: "NOT \"IsGift\" OR \"PurchasePrice\" = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PurchaseItems_UnitBasePrice_NonNegative",
                table: "PurchaseItems",
                sql: "\"UnitBasePrice\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseItems_DiscountAmount_NonNegative",
                table: "PurchaseItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseItems_DiscountAmount_NotExceedBasePrice",
                table: "PurchaseItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseItems_DiscountPercent_Range",
                table: "PurchaseItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseItems_Gift_ZeroPurchasePrice",
                table: "PurchaseItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PurchaseItems_UnitBasePrice_NonNegative",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "DiscountPercent",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "IsGift",
                table: "PurchaseItems");

            migrationBuilder.DropColumn(
                name: "UnitBasePrice",
                table: "PurchaseItems");
        }
    }
}

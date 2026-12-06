using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSalePriceFromProductAndBindPriceHistoryToStockLot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPriceHistories_Products_ProductId",
                table: "ProductPriceHistories");

            // پاکسازی رکوردهای تستی بدون محموله قبلی پیش از اتصال کلید خارجی به StockLots
            migrationBuilder.Sql("""DELETE FROM "ProductPriceHistories";""");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SalePrice",
                table: "Products");

            migrationBuilder.RenameColumn(
                name: "ProductId",
                table: "ProductPriceHistories",
                newName: "StockLotId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductPriceHistories_ProductId",
                table: "ProductPriceHistories",
                newName: "IX_ProductPriceHistories_StockLotId");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "StockLots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NewPurchasePrice",
                table: "ProductPriceHistories",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "OldPurchasePrice",
                table: "ProductPriceHistories",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductPriceHistories_NewPurchasePrice_NonNegative",
                table: "ProductPriceHistories",
                sql: "\"NewPurchasePrice\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductPriceHistories_OldPurchasePrice_NonNegative",
                table: "ProductPriceHistories",
                sql: "\"OldPurchasePrice\" IS NULL OR \"OldPurchasePrice\" >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPriceHistories_StockLots_StockLotId",
                table: "ProductPriceHistories",
                column: "StockLotId",
                principalTable: "StockLots",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductPriceHistories_StockLots_StockLotId",
                table: "ProductPriceHistories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductPriceHistories_NewPurchasePrice_NonNegative",
                table: "ProductPriceHistories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductPriceHistories_OldPurchasePrice_NonNegative",
                table: "ProductPriceHistories");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "StockLots");

            migrationBuilder.DropColumn(
                name: "NewPurchasePrice",
                table: "ProductPriceHistories");

            migrationBuilder.DropColumn(
                name: "OldPurchasePrice",
                table: "ProductPriceHistories");

            migrationBuilder.RenameColumn(
                name: "StockLotId",
                table: "ProductPriceHistories",
                newName: "ProductId");

            migrationBuilder.RenameIndex(
                name: "IX_ProductPriceHistories_StockLotId",
                table: "ProductPriceHistories",
                newName: "IX_ProductPriceHistories_ProductId");

            migrationBuilder.AddColumn<decimal>(
                name: "SalePrice",
                table: "Products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_SalePrice_NonNegative",
                table: "Products",
                sql: "\"SalePrice\" IS NULL OR \"SalePrice\" >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductPriceHistories_Products_ProductId",
                table: "ProductPriceHistories",
                column: "ProductId",
                principalTable: "Products",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

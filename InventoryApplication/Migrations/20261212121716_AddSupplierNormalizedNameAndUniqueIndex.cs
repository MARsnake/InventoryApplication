using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierNormalizedNameAndUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Suppliers",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            // مقداردهی اولیه ستون NormalizedName برای تأمین‌کنندگان موجود قبل از ایجاد ایندکس یکتا
            migrationBuilder.Sql("""
                UPDATE "Suppliers"
                SET "NormalizedName" = LOWER(REGEXP_REPLACE(BTRIM(REPLACE(REPLACE(REPLACE("Name", 'ي', 'ی'), 'ى', 'ی'), 'ك', 'ک')), '\s+', ' ', 'g'))
                WHERE "NormalizedName" = '';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_NormalizedName",
                table: "Suppliers",
                column: "NormalizedName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Suppliers_NormalizedName",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Suppliers");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApplication.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogNormalizedNamesAndUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SubCategories_CategoryId_Name",
                table: "SubCategories");

            migrationBuilder.DropIndex(
                name: "IX_Categories_Name",
                table: "Categories");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "SubCategories",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NormalizedName",
                table: "Categories",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            // مقداردهی اولیه ستون NormalizedName برای رکوردهای موجود قبل از ایجاد ایندکس‌های یکتا
            migrationBuilder.Sql("""UPDATE "Categories" SET "NormalizedName" = LOWER(BTRIM("Name")) WHERE "NormalizedName" = '';""");
            migrationBuilder.Sql("""UPDATE "SubCategories" SET "NormalizedName" = LOWER(BTRIM("Name")) WHERE "NormalizedName" = '';""");
            migrationBuilder.Sql("""UPDATE "Products" SET "NormalizedName" = LOWER(BTRIM("Name")) WHERE "NormalizedName" = '';""");

            migrationBuilder.CreateIndex(
                name: "IX_SubCategories_CategoryId_NormalizedName",
                table: "SubCategories",
                columns: new[] { "CategoryId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_SubCategoryId_NormalizedName",
                table: "Products",
                columns: new[] { "SubCategoryId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_NormalizedName",
                table: "Categories",
                column: "NormalizedName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SubCategories_CategoryId_NormalizedName",
                table: "SubCategories");

            migrationBuilder.DropIndex(
                name: "IX_Products_SubCategoryId_NormalizedName",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_NormalizedName",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "SubCategories");

            migrationBuilder.DropColumn(
                name: "NormalizedName",
                table: "Categories");

            migrationBuilder.CreateIndex(
                name: "IX_SubCategories_CategoryId_Name",
                table: "SubCategories",
                columns: new[] { "CategoryId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);
        }
    }
}

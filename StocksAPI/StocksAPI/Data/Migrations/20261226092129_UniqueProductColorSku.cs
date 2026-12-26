using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StocksAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class UniqueProductColorSku : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ProductColor_Sku",
                table: "ProductColor",
                column: "Sku",
                unique: true,
                filter: "\"Sku\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductColor_Sku",
                table: "ProductColor");
        }
    }
}

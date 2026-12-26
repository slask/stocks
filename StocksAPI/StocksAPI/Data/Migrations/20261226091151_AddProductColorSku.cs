using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StocksAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductColorSku : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Sku",
                table: "ProductColor",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sku",
                table: "ProductColor");
        }
    }
}

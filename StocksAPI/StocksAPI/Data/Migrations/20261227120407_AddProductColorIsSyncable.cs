using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StocksAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductColorIsSyncable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSyncable",
                table: "ProductColor",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsSyncable",
                table: "ProductColor");
        }
    }
}

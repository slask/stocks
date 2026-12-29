using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StocksAPI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinalizedShopOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinalizedShopOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinalizedShopOrders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinalizedShopOrders_OrderDate_OrderNumber",
                table: "FinalizedShopOrders",
                columns: new[] { "OrderDate", "OrderNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinalizedShopOrders");
        }
    }
}

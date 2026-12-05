using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BL_E_Order_Auto.Migrations
{
    /// <inheritdoc />
    public partial class AddPackStockQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PackStockQuantity",
                table: "Products",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PackStockQuantity",
                table: "Products");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BL_E_Order_Auto.Migrations
{
    /// <inheritdoc />
    public partial class AddUserLastBirthdayEmailYear : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LastBirthdayEmailYear",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "LastBirthdayEmailYear",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastBirthdayEmailYear",
                table: "Users");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDapper.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PriceSek",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceSek",
                table: "Bookings");
        }
    }
}

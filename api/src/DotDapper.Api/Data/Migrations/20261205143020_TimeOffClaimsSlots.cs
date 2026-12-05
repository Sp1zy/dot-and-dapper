using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotDapper.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TimeOffClaimsSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedUtc",
                table: "TimeOff",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()"); // existing rows get "now" instead of year 1

            migrationBuilder.AlterColumn<Guid>(
                name: "BookingId",
                table: "BookingSlots",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<int>(
                name: "TimeOffId",
                table: "BookingSlots",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingSlots_TimeOffId",
                table: "BookingSlots",
                column: "TimeOffId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BookingSlot_Owner",
                table: "BookingSlots",
                sql: "([BookingId] IS NOT NULL AND [TimeOffId] IS NULL) OR ([BookingId] IS NULL AND [TimeOffId] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_BookingSlots_TimeOff_TimeOffId",
                table: "BookingSlots",
                column: "TimeOffId",
                principalTable: "TimeOff",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Time-off slot rows have no booking; remove them before BookingId becomes required again.
            migrationBuilder.Sql("DELETE FROM [BookingSlots] WHERE [BookingId] IS NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_BookingSlots_TimeOff_TimeOffId",
                table: "BookingSlots");

            migrationBuilder.DropIndex(
                name: "IX_BookingSlots_TimeOffId",
                table: "BookingSlots");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BookingSlot_Owner",
                table: "BookingSlots");

            migrationBuilder.DropColumn(
                name: "CreatedUtc",
                table: "TimeOff");

            migrationBuilder.DropColumn(
                name: "TimeOffId",
                table: "BookingSlots");

            migrationBuilder.AlterColumn<Guid>(
                name: "BookingId",
                table: "BookingSlots",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}

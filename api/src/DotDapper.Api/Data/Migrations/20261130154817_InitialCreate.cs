using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DotDapper.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Barbers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Initial = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Color = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TaglineEn = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TaglineSv = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Barbers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Services",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NameEn = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NameSv = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    DescriptionEn = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescriptionSv = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    PriceSek = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Services", x => x.Id);
                    table.CheckConstraint("CK_Service_Duration", "[DurationMinutes] > 0 AND [DurationMinutes] <= 240");
                });

            migrationBuilder.CreateTable(
                name: "TimeOff",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarberId = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeOff", x => x.Id);
                    table.CheckConstraint("CK_TimeOff_Range", "[StartUtc] < [EndUtc]");
                    table.ForeignKey(
                        name: "FK_TimeOff_Barbers_BarberId",
                        column: x => x.BarberId,
                        principalTable: "Barbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkingHours",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BarberId = table.Column<int>(type: "int", nullable: false),
                    DayOfWeek = table.Column<int>(type: "int", nullable: false),
                    Start = table.Column<TimeOnly>(type: "time", nullable: false),
                    End = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkingHours", x => x.Id);
                    table.CheckConstraint("CK_WorkingHours_Range", "[Start] < [End]");
                    table.ForeignKey(
                        name: "FK_WorkingHours_Barbers_BarberId",
                        column: x => x.BarberId,
                        principalTable: "Barbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BarberServices",
                columns: table => new
                {
                    BarberId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BarberServices", x => new { x.BarberId, x.ServiceId });
                    table.ForeignKey(
                        name: "FK_BarberServices_Barbers_BarberId",
                        column: x => x.BarberId,
                        principalTable: "Barbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BarberServices_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublicCode = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    BarberId = table.Column<int>(type: "int", nullable: false),
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    StartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CustomerName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Language = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CancelTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                    table.CheckConstraint("CK_Booking_Range", "[StartUtc] < [EndUtc]");
                    table.ForeignKey(
                        name: "FK_Bookings_Barbers_BarberId",
                        column: x => x.BarberId,
                        principalTable: "Barbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Bookings_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BookingSlots",
                columns: table => new
                {
                    BarberId = table.Column<int>(type: "int", nullable: false),
                    SlotStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingSlots", x => new { x.BarberId, x.SlotStartUtc });
                    table.ForeignKey(
                        name: "FK_BookingSlots_Barbers_BarberId",
                        column: x => x.BarberId,
                        principalTable: "Barbers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BookingSlots_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Barbers",
                columns: new[] { "Id", "Color", "Initial", "IsActive", "Name", "Slug", "SortOrder", "TaglineEn", "TaglineSv" },
                values: new object[,]
                {
                    { 1, "#c8102e", "V", true, "Vinnie", "vinnie", 1, "The fade king", "Fadekungen" },
                    { 2, "#1d2a44", "S", true, "Sofia", "sofia", 2, "Scissor wizard", "Saxkonstnären" },
                    { 3, "#2c8a74", "A", true, "Ali", "ali", 3, "Razor sharp", "Rakbladsvass" }
                });

            migrationBuilder.InsertData(
                table: "Services",
                columns: new[] { "Id", "DescriptionEn", "DescriptionSv", "DurationMinutes", "NameEn", "NameSv", "PriceSek", "Slug", "SortOrder" },
                values: new object[,]
                {
                    { 1, "Scissor & clipper cut, wash and style.", "Sax- och maskinklippning, tvätt och styling.", 45, "Classic Cut", "Klassisk klippning", 395, "classic-cut", 1 },
                    { 2, "Zero fade blended to perfection.", "Fade från noll med perfekt övergång.", 50, "Skin Fade", "Skin Fade", 450, "skin-fade", 2 },
                    { 3, "Shape, line-up and beard oil.", "Formning, konturer och skäggolja.", 25, "Beard Trim", "Skäggtrimning", 250, "beard-trim", 3 },
                    { 4, "The full works — our most booked.", "Hela paketet — vår mest bokade.", 70, "Cut + Beard", "Klipp + skägg", 595, "cut-and-beard", 4 },
                    { 5, "Straight razor, hot towels, old-school.", "Rakkniv, varma handdukar, old school.", 40, "Hot Towel Shave", "Rakning med varm handduk", 395, "hot-towel-shave", 5 },
                    { 6, "Under 12s. Lollipop included.", "Under 12 år. Klubba ingår.", 30, "Kids Cut", "Barnklippning", 295, "kids-cut", 6 }
                });

            migrationBuilder.InsertData(
                table: "BarberServices",
                columns: new[] { "BarberId", "ServiceId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 1, 2 },
                    { 1, 3 },
                    { 1, 4 },
                    { 1, 6 },
                    { 2, 1 },
                    { 2, 2 },
                    { 2, 4 },
                    { 2, 6 },
                    { 3, 1 },
                    { 3, 3 },
                    { 3, 4 },
                    { 3, 5 }
                });

            migrationBuilder.InsertData(
                table: "WorkingHours",
                columns: new[] { "Id", "BarberId", "DayOfWeek", "End", "Start" },
                values: new object[,]
                {
                    { 1, 1, 1, new TimeOnly(12, 0, 0), new TimeOnly(9, 0, 0) },
                    { 2, 1, 1, new TimeOnly(17, 0, 0), new TimeOnly(13, 0, 0) },
                    { 3, 1, 2, new TimeOnly(12, 0, 0), new TimeOnly(9, 0, 0) },
                    { 4, 1, 2, new TimeOnly(17, 0, 0), new TimeOnly(13, 0, 0) },
                    { 5, 1, 3, new TimeOnly(12, 0, 0), new TimeOnly(9, 0, 0) },
                    { 6, 1, 3, new TimeOnly(17, 0, 0), new TimeOnly(13, 0, 0) },
                    { 7, 1, 4, new TimeOnly(12, 0, 0), new TimeOnly(9, 0, 0) },
                    { 8, 1, 4, new TimeOnly(17, 0, 0), new TimeOnly(13, 0, 0) },
                    { 9, 1, 5, new TimeOnly(12, 0, 0), new TimeOnly(9, 0, 0) },
                    { 10, 1, 5, new TimeOnly(17, 0, 0), new TimeOnly(13, 0, 0) },
                    { 11, 2, 2, new TimeOnly(19, 0, 0), new TimeOnly(11, 0, 0) },
                    { 12, 2, 3, new TimeOnly(19, 0, 0), new TimeOnly(11, 0, 0) },
                    { 13, 2, 4, new TimeOnly(19, 0, 0), new TimeOnly(11, 0, 0) },
                    { 14, 2, 5, new TimeOnly(19, 0, 0), new TimeOnly(11, 0, 0) },
                    { 15, 2, 6, new TimeOnly(16, 0, 0), new TimeOnly(10, 0, 0) },
                    { 16, 3, 1, new TimeOnly(19, 0, 0), new TimeOnly(12, 0, 0) },
                    { 17, 3, 3, new TimeOnly(19, 0, 0), new TimeOnly(12, 0, 0) },
                    { 18, 3, 4, new TimeOnly(19, 0, 0), new TimeOnly(12, 0, 0) },
                    { 19, 3, 6, new TimeOnly(16, 0, 0), new TimeOnly(10, 0, 0) }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Barbers_Slug",
                table: "Barbers",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BarberServices_ServiceId",
                table: "BarberServices",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BarberId_StartUtc",
                table: "Bookings",
                columns: new[] { "BarberId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_PublicCode",
                table: "Bookings",
                column: "PublicCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ServiceId",
                table: "Bookings",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_BookingSlots_BookingId",
                table: "BookingSlots",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_Services_Slug",
                table: "Services",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TimeOff_BarberId_StartUtc",
                table: "TimeOff",
                columns: new[] { "BarberId", "StartUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkingHours_BarberId_DayOfWeek",
                table: "WorkingHours",
                columns: new[] { "BarberId", "DayOfWeek" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BarberServices");

            migrationBuilder.DropTable(
                name: "BookingSlots");

            migrationBuilder.DropTable(
                name: "TimeOff");

            migrationBuilder.DropTable(
                name: "WorkingHours");

            migrationBuilder.DropTable(
                name: "Bookings");

            migrationBuilder.DropTable(
                name: "Barbers");

            migrationBuilder.DropTable(
                name: "Services");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttendanceConfirm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AttendanceConfirmedUtc",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttendanceTokenHash",
                table: "Bookings",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_AttendanceTokenHash",
                table: "Bookings",
                column: "AttendanceTokenHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_AttendanceTokenHash",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AttendanceConfirmedUtc",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AttendanceTokenHash",
                table: "Bookings");
        }
    }
}

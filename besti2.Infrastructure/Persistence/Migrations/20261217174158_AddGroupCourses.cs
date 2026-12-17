using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_EmployeeId_StartUtc",
                table: "Bookings");

            migrationBuilder.AddColumn<int>(
                name: "MaxParticipants",
                table: "Services",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "CourseDateId",
                table: "Bookings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourseDates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Days = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseDates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseDates_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseDates_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000001"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000002"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000003"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000001"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000002"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000003"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a3333333-0000-0000-0000-000000000001"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a3333333-0000-0000-0000-000000000002"),
                column: "MaxParticipants",
                value: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_CourseDateId",
                table: "Bookings",
                column: "CourseDateId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EmployeeId_StartUtc",
                table: "Bookings",
                columns: new[] { "EmployeeId", "StartUtc" },
                unique: true,
                filter: "[Status] <> 'Avlyst' AND [CourseDateId] IS NULL")
                .Annotation("SqlServer:Include", new[] { "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseDates_EmployeeId_StartUtc",
                table: "CourseDates",
                columns: new[] { "EmployeeId", "StartUtc" })
                .Annotation("SqlServer:Include", new[] { "EndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseDates_ServiceId_StartUtc",
                table: "CourseDates",
                columns: new[] { "ServiceId", "StartUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_CourseDates_CourseDateId",
                table: "Bookings",
                column: "CourseDateId",
                principalTable: "CourseDates",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_CourseDates_CourseDateId",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "CourseDates");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_CourseDateId",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_EmployeeId_StartUtc",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "MaxParticipants",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "CourseDateId",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_EmployeeId_StartUtc",
                table: "Bookings",
                columns: new[] { "EmployeeId", "StartUtc" },
                unique: true,
                filter: "[Status] <> 'Avlyst'")
                .Annotation("SqlServer:Include", new[] { "EndUtc" });
        }
    }
}

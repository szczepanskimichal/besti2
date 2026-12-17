using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVisitAddress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AtCustomer",
                table: "Services",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VisitAddress",
                table: "Bookings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000001"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000002"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a1111111-0000-0000-0000-000000000003"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000001"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000002"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a2222222-0000-0000-0000-000000000003"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a3333333-0000-0000-0000-000000000001"),
                column: "AtCustomer",
                value: false);

            migrationBuilder.UpdateData(
                table: "Services",
                keyColumn: "Id",
                keyValue: new Guid("a3333333-0000-0000-0000-000000000002"),
                column: "AtCustomer",
                value: false);

            // BESTI's example cleaning page (made before this existed): every job is done at the customer's place
            migrationBuilder.Sql(
                "UPDATE s SET AtCustomer = 1 FROM Services s JOIN Businesses b ON b.Id = s.BusinessId " +
                "WHERE b.IsDemo = 1 AND b.Slug IN ('besti-demo-renhold', 'besti-demo-handverk', 'besti-demo-gartner')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AtCustomer",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "VisitAddress",
                table: "Bookings");
        }
    }
}

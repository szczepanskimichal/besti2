using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessOwnerInvite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OwnerInviteEmail",
                table: "Businesses",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OwnerInviteExpiresUtc",
                table: "Businesses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OwnerInviteTokenHash",
                table: "Businesses",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"),
                columns: new[] { "OwnerInviteEmail", "OwnerInviteExpiresUtc", "OwnerInviteTokenHash" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                columns: new[] { "OwnerInviteEmail", "OwnerInviteExpiresUtc", "OwnerInviteTokenHash" },
                values: new object[] { null, null, null });

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"),
                columns: new[] { "OwnerInviteEmail", "OwnerInviteExpiresUtc", "OwnerInviteTokenHash" },
                values: new object[] { null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_OwnerInviteTokenHash",
                table: "Businesses",
                column: "OwnerInviteTokenHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Businesses_OwnerInviteTokenHash",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "OwnerInviteEmail",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "OwnerInviteExpiresUtc",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "OwnerInviteTokenHash",
                table: "Businesses");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessReferrals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReferralCode",
                table: "Businesses",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReferredByBusinessId",
                table: "Businesses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"),
                columns: new[] { "ReferralCode", "ReferredByBusinessId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                columns: new[] { "ReferralCode", "ReferredByBusinessId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "Businesses",
                keyColumn: "Id",
                keyValue: new Guid("33333333-3333-3333-3333-333333333333"),
                columns: new[] { "ReferralCode", "ReferredByBusinessId" },
                values: new object[] { null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_ReferralCode",
                table: "Businesses",
                column: "ReferralCode",
                unique: true,
                filter: "[ReferralCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_ReferredByBusinessId",
                table: "Businesses",
                column: "ReferredByBusinessId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Businesses_ReferralCode",
                table: "Businesses");

            migrationBuilder.DropIndex(
                name: "IX_Businesses_ReferredByBusinessId",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "ReferralCode",
                table: "Businesses");

            migrationBuilder.DropColumn(
                name: "ReferredByBusinessId",
                table: "Businesses");
        }
    }
}

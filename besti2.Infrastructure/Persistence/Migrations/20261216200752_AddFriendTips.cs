using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFriendTips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipsCode",
                table: "AspNetUsers",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FriendTips",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BusinessId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferrerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FriendUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FriendBookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FriendTips", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FriendTips_Bookings_FriendBookingId",
                        column: x => x.FriendBookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FriendTips_Businesses_BusinessId",
                        column: x => x.BusinessId,
                        principalTable: "Businesses",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TipsCode",
                table: "AspNetUsers",
                column: "TipsCode",
                unique: true,
                filter: "[TipsCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FriendTips_BusinessId_FriendUserId",
                table: "FriendTips",
                columns: new[] { "BusinessId", "FriendUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FriendTips_FriendBookingId",
                table: "FriendTips",
                column: "FriendBookingId");

            migrationBuilder.CreateIndex(
                name: "IX_FriendTips_ReferrerUserId",
                table: "FriendTips",
                column: "ReferrerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FriendTips");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_TipsCode",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "TipsCode",
                table: "AspNetUsers");
        }
    }
}

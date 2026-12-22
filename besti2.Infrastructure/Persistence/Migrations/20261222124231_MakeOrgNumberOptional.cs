using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace besti2.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MakeOrgNumberOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Businesses_OrgNumber",
                table: "Businesses");

            migrationBuilder.AlterColumn<string>(
                name: "OrgNumber",
                table: "Businesses",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9);

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_OrgNumber",
                table: "Businesses",
                column: "OrgNumber",
                unique: true,
                filter: "[OrgNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Businesses_OrgNumber",
                table: "Businesses");

            migrationBuilder.AlterColumn<string>(
                name: "OrgNumber",
                table: "Businesses",
                type: "nvarchar(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(9)",
                oldMaxLength: 9,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Businesses_OrgNumber",
                table: "Businesses",
                column: "OrgNumber",
                unique: true);
        }
    }
}

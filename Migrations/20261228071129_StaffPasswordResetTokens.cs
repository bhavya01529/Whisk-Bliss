using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Whisk_Bliss.Migrations
{
    /// <inheritdoc />
    public partial class StaffPasswordResetTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffPasswordResetTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffPasswordResetTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffPasswordResetTokens_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffPasswordResetTokens_StaffId_ExpiresAtUtc",
                table: "StaffPasswordResetTokens",
                columns: new[] { "StaffId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StaffPasswordResetTokens_TokenHash",
                table: "StaffPasswordResetTokens",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffPasswordResetTokens");
        }
    }
}

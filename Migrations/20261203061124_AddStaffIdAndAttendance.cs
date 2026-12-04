using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Whisk_Bliss.Migrations;

public partial class AddStaffIdAndAttendance : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsActive",
            table: "Staff",
            type: "bit",
            nullable: false,
            defaultValue: true);

        // Add nullable, populate existing rows from the non-reused integer Id,
        // then make StaffId required and unique.
        migrationBuilder.AddColumn<string>(
            name: "StaffId",
            table: "Staff",
            type: "nvarchar(12)",
            maxLength: 12,
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE dbo.Staff
            SET StaffId = N'WB' + CASE WHEN Id < 10 THEN N'0' ELSE N'' END + CONVERT(nvarchar(12), Id)
            WHERE StaffId IS NULL;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "StaffId",
            table: "Staff",
            type: "nvarchar(12)",
            maxLength: 12,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(12)",
            oldMaxLength: 12,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Staff_StaffId",
            table: "Staff",
            column: "StaffId",
            unique: true);

        migrationBuilder.CreateTable(
            name: "StaffAttendance",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StaffRecordId = table.Column<int>(type: "int", nullable: false),
                LoginTimeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                LogoutTimeUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StaffAttendance", x => x.Id);
                table.ForeignKey(
                    name: "FK_StaffAttendance_Staff_StaffRecordId",
                    column: x => x.StaffRecordId,
                    principalTable: "Staff",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StaffAttendance_StaffRecordId_LogoutTimeUtc",
            table: "StaffAttendance",
            columns: new[] { "StaffRecordId", "LogoutTimeUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StaffAttendance");

        migrationBuilder.DropIndex(
            name: "IX_Staff_StaffId",
            table: "Staff");

        migrationBuilder.DropColumn(name: "IsActive", table: "Staff");
        migrationBuilder.DropColumn(name: "StaffId", table: "Staff");
    }
}



using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Whisk_Bliss.Migrations;

public partial class StoreStaffAttendanceInIndiaTime : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Existing values are UTC. Shift them to IST before renaming the columns.
        migrationBuilder.Sql("""
            UPDATE dbo.StaffAttendance
            SET LoginTimeUtc = DATEADD(MINUTE, 330, LoginTimeUtc),
                LogoutTimeUtc = CASE
                    WHEN LogoutTimeUtc IS NULL THEN NULL
                    ELSE DATEADD(MINUTE, 330, LogoutTimeUtc)
                END;
            """);

        migrationBuilder.RenameColumn(
            name: "LogoutTimeUtc",
            table: "StaffAttendance",
            newName: "LogoutTimeIndia");

        migrationBuilder.RenameColumn(
            name: "LoginTimeUtc",
            table: "StaffAttendance",
            newName: "LoginTimeIndia");

        migrationBuilder.RenameIndex(
            name: "IX_StaffAttendance_StaffRecordId_LogoutTimeUtc",
            table: "StaffAttendance",
            newName: "IX_StaffAttendance_StaffRecordId_LogoutTimeIndia");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "LogoutTimeIndia",
            table: "StaffAttendance",
            newName: "LogoutTimeUtc");

        migrationBuilder.RenameColumn(
            name: "LoginTimeIndia",
            table: "StaffAttendance",
            newName: "LoginTimeUtc");

        migrationBuilder.RenameIndex(
            name: "IX_StaffAttendance_StaffRecordId_LogoutTimeIndia",
            table: "StaffAttendance",
            newName: "IX_StaffAttendance_StaffRecordId_LogoutTimeUtc");

        // Restore values to UTC when rolling back this migration.
        migrationBuilder.Sql("""
            UPDATE dbo.StaffAttendance
            SET LoginTimeUtc = DATEADD(MINUTE, -330, LoginTimeUtc),
                LogoutTimeUtc = CASE
                    WHEN LogoutTimeUtc IS NULL THEN NULL
                    ELSE DATEADD(MINUTE, -330, LogoutTimeUtc)
                END;
            """);
    }
}

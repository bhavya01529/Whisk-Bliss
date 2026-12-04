using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Whisk_Bliss.Migrations;

public partial class SimplifyStaffTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Remove Identity role/claim/token tables because this project now uses
        // a simple Staff table and cookie authentication.
        migrationBuilder.DropTable(name: "AspNetRoleClaims");
        migrationBuilder.DropTable(name: "AspNetUserClaims");
        migrationBuilder.DropTable(name: "AspNetUserLogins");
        migrationBuilder.DropTable(name: "AspNetUserRoles");
        migrationBuilder.DropTable(name: "AspNetUserTokens");
        migrationBuilder.DropTable(name: "AspNetRoles");

        // Preserve the requested staff data and assign new integer IDs.
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'dbo.Staff_New', N'U') IS NOT NULL
                DROP TABLE dbo.Staff_New;

            CREATE TABLE dbo.Staff_New
            (
                Id int IDENTITY(1,1) NOT NULL,
                DisplayName nvarchar(100) NOT NULL,
                Email nvarchar(256) NOT NULL,
                PhoneNumber nvarchar(30) NOT NULL,
                PasswordHash nvarchar(max) NOT NULL
            );

            ;WITH StaffSource AS
            (
                SELECT
                    Id AS OldId,
                    COALESCE(NULLIF(LTRIM(RTRIM(DisplayName)), N''), N'') AS DisplayName,
                    CASE
                        WHEN Email IS NULL OR LTRIM(RTRIM(Email)) = N''
                            THEN CONCAT(N'legacy-', ROW_NUMBER() OVER (ORDER BY Id), N'@invalid.local')
                        ELSE LOWER(LTRIM(RTRIM(Email)))
                    END AS Email,
                    COALESCE(PhoneNumber, N'') AS PhoneNumber,
                    COALESCE(PasswordHash, N'') AS PasswordHash
                FROM dbo.Staff
            )
            INSERT INTO dbo.Staff_New (DisplayName, Email, PhoneNumber, PasswordHash)
            SELECT DisplayName, Email, PhoneNumber, PasswordHash
            FROM StaffSource
            ORDER BY OldId;

            CREATE UNIQUE INDEX IX_Staff_Email ON dbo.Staff_New (Email);

            DROP TABLE dbo.Staff;

            EXEC sp_rename N'dbo.Staff_New', N'Staff';
            ALTER TABLE dbo.Staff ADD CONSTRAINT PK_Staff PRIMARY KEY (Id);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException(
            "This migration changes Staff IDs from Identity strings to integers and removes Identity tables. " +
            "Restore the database backup to undo it.");
    }
}


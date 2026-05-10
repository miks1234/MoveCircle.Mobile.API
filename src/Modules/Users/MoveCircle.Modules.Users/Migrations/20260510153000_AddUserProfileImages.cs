using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Users.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Users.Migrations;

[DbContext(typeof(UsersDbContext))]
[Migration("20260510153000_AddUserProfileImages")]
public partial class AddUserProfileImages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'users.Users', N'ProfileImageBlobName') IS NULL
            BEGIN
                ALTER TABLE users.Users
                ADD ProfileImageBlobName nvarchar(500) NULL;
            END;

            IF COL_LENGTH(N'users.Users', N'ProfileImageFileName') IS NULL
            BEGIN
                ALTER TABLE users.Users
                ADD ProfileImageFileName nvarchar(260) NULL;
            END;

            IF COL_LENGTH(N'users.Users', N'ProfileImageContentType') IS NULL
            BEGIN
                ALTER TABLE users.Users
                ADD ProfileImageContentType nvarchar(100) NULL;
            END;

            IF COL_LENGTH(N'users.Users', N'ProfileImageLength') IS NULL
            BEGIN
                ALTER TABLE users.Users
                ADD ProfileImageLength bigint NULL;
            END;

            IF COL_LENGTH(N'users.Users', N'ProfileImageUpdatedAtUtc') IS NULL
            BEGIN
                ALTER TABLE users.Users
                ADD ProfileImageUpdatedAtUtc datetimeoffset NULL;
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'users.Users', N'ProfileImageUpdatedAtUtc') IS NOT NULL
                ALTER TABLE users.Users DROP COLUMN ProfileImageUpdatedAtUtc;

            IF COL_LENGTH(N'users.Users', N'ProfileImageLength') IS NOT NULL
                ALTER TABLE users.Users DROP COLUMN ProfileImageLength;

            IF COL_LENGTH(N'users.Users', N'ProfileImageContentType') IS NOT NULL
                ALTER TABLE users.Users DROP COLUMN ProfileImageContentType;

            IF COL_LENGTH(N'users.Users', N'ProfileImageFileName') IS NOT NULL
                ALTER TABLE users.Users DROP COLUMN ProfileImageFileName;

            IF COL_LENGTH(N'users.Users', N'ProfileImageBlobName') IS NOT NULL
                ALTER TABLE users.Users DROP COLUMN ProfileImageBlobName;
            """);
    }
}

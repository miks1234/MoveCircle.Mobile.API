using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Groups.Migrations;

[DbContext(typeof(GroupsDbContext))]
[Migration("20260510154000_AddGroupProfileImages")]
public partial class AddGroupProfileImages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'groups.Groups', N'ProfileImageBlobName') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD ProfileImageBlobName nvarchar(500) NULL;
            END;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageFileName') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD ProfileImageFileName nvarchar(260) NULL;
            END;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageContentType') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD ProfileImageContentType nvarchar(100) NULL;
            END;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageLength') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD ProfileImageLength bigint NULL;
            END;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageUpdatedAtUtc') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD ProfileImageUpdatedAtUtc datetimeoffset NULL;
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'groups.Groups', N'ProfileImageUpdatedAtUtc') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN ProfileImageUpdatedAtUtc;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageLength') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN ProfileImageLength;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageContentType') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN ProfileImageContentType;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageFileName') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN ProfileImageFileName;

            IF COL_LENGTH(N'groups.Groups', N'ProfileImageBlobName') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN ProfileImageBlobName;
            """);
    }
}

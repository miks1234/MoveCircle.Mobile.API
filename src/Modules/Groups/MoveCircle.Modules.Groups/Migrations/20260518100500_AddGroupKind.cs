using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Groups.Migrations;

[DbContext(typeof(GroupsDbContext))]
[Migration("20260518100500_AddGroupKind")]
public partial class AddGroupKind : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'groups.Groups', N'Kind') IS NULL
            BEGIN
                ALTER TABLE groups.Groups
                ADD Kind nvarchar(32) NOT NULL CONSTRAINT DF_Groups_Kind DEFAULT N'Community';
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'groups.Groups', N'Kind') IS NOT NULL
                ALTER TABLE groups.Groups DROP COLUMN Kind;
            """);
    }
}

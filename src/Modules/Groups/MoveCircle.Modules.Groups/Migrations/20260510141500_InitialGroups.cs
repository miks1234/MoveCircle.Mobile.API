using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Groups.Migrations;

[DbContext(typeof(GroupsDbContext))]
[Migration("20260510141500_InitialGroups")]
public partial class InitialGroups : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'groups') IS NULL
                EXEC(N'CREATE SCHEMA groups');

            IF OBJECT_ID(N'groups.Groups', N'U') IS NULL
            BEGIN
                CREATE TABLE groups.Groups
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Groups PRIMARY KEY,
                    Name nvarchar(120) NOT NULL,
                    Description nvarchar(1000) NULL,
                    JoinPolicy nvarchar(32) NOT NULL,
                    CreatedByUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    UpdatedAtUtc datetimeoffset NULL
                );
            END;

            IF OBJECT_ID(N'groups.GroupActivities', N'U') IS NULL
            BEGIN
                CREATE TABLE groups.GroupActivities
                (
                    GroupId uniqueidentifier NOT NULL,
                    Activity nvarchar(40) NOT NULL,
                    CONSTRAINT PK_GroupActivities PRIMARY KEY (GroupId, Activity),
                    CONSTRAINT FK_GroupActivities_Groups_GroupId
                        FOREIGN KEY (GroupId) REFERENCES groups.Groups (Id)
                        ON DELETE CASCADE
                );
            END;

            IF OBJECT_ID(N'groups.GroupMemberships', N'U') IS NULL
            BEGIN
                CREATE TABLE groups.GroupMemberships
                (
                    GroupId uniqueidentifier NOT NULL,
                    UserId uniqueidentifier NOT NULL,
                    Role nvarchar(20) NOT NULL,
                    Status nvarchar(20) NOT NULL,
                    RequestedAtUtc datetimeoffset NOT NULL,
                    JoinedAtUtc datetimeoffset NULL,
                    RespondedAtUtc datetimeoffset NULL,
                    RespondedByUserId uniqueidentifier NULL,
                    CONSTRAINT PK_GroupMemberships PRIMARY KEY (GroupId, UserId),
                    CONSTRAINT FK_GroupMemberships_Groups_GroupId
                        FOREIGN KEY (GroupId) REFERENCES groups.Groups (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Groups_Name'
                    AND object_id = OBJECT_ID(N'groups.Groups'))
            BEGIN
                CREATE INDEX IX_Groups_Name
                ON groups.Groups (Name);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Groups_CreatedByUserId'
                    AND object_id = OBJECT_ID(N'groups.Groups'))
            BEGIN
                CREATE INDEX IX_Groups_CreatedByUserId
                ON groups.Groups (CreatedByUserId);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_GroupActivities_Activity'
                    AND object_id = OBJECT_ID(N'groups.GroupActivities'))
            BEGIN
                CREATE INDEX IX_GroupActivities_Activity
                ON groups.GroupActivities (Activity);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_GroupMemberships_UserId_Status'
                    AND object_id = OBJECT_ID(N'groups.GroupMemberships'))
            BEGIN
                CREATE INDEX IX_GroupMemberships_UserId_Status
                ON groups.GroupMemberships (UserId, Status);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_GroupMemberships_GroupId_Status'
                    AND object_id = OBJECT_ID(N'groups.GroupMemberships'))
            BEGIN
                CREATE INDEX IX_GroupMemberships_GroupId_Status
                ON groups.GroupMemberships (GroupId, Status);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'groups.GroupMemberships', N'U') IS NOT NULL
                DROP TABLE groups.GroupMemberships;

            IF OBJECT_ID(N'groups.GroupActivities', N'U') IS NOT NULL
                DROP TABLE groups.GroupActivities;

            IF OBJECT_ID(N'groups.Groups', N'U') IS NOT NULL
                DROP TABLE groups.Groups;
            """);
    }
}

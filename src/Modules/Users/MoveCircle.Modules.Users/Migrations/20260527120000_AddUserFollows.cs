using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Users.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Users.Migrations;

[DbContext(typeof(UsersDbContext))]
[Migration("20260527120000_AddUserFollows")]
public partial class AddUserFollows : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'users.UserFollows', N'U') IS NULL
            BEGIN
                CREATE TABLE users.UserFollows
                (
                    FollowerUserId uniqueidentifier NOT NULL,
                    FollowedUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    CONSTRAINT PK_UserFollows PRIMARY KEY (FollowerUserId, FollowedUserId),
                    CONSTRAINT CK_UserFollows_CannotFollowSelf CHECK (FollowerUserId <> FollowedUserId),
                    CONSTRAINT FK_UserFollows_Users_FollowerUserId
                        FOREIGN KEY (FollowerUserId) REFERENCES users.Users (Id),
                    CONSTRAINT FK_UserFollows_Users_FollowedUserId
                        FOREIGN KEY (FollowedUserId) REFERENCES users.Users (Id)
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_UserFollows_FollowerUserId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'users.UserFollows'))
            BEGIN
                CREATE INDEX IX_UserFollows_FollowerUserId_CreatedAtUtc
                ON users.UserFollows (FollowerUserId, CreatedAtUtc DESC);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_UserFollows_FollowedUserId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'users.UserFollows'))
            BEGIN
                CREATE INDEX IX_UserFollows_FollowedUserId_CreatedAtUtc
                ON users.UserFollows (FollowedUserId, CreatedAtUtc DESC);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'users.UserFollows', N'U') IS NOT NULL
                DROP TABLE users.UserFollows;
            """);
    }
}

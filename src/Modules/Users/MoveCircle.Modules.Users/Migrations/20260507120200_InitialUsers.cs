using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Users.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Users.Migrations;

[DbContext(typeof(UsersDbContext))]
[Migration("20260507120200_InitialUsers")]
public partial class InitialUsers : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'users') IS NULL
                EXEC(N'CREATE SCHEMA users');

            IF OBJECT_ID(N'users.Users', N'U') IS NULL
            BEGIN
                CREATE TABLE users.Users
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
                    Email nvarchar(320) NOT NULL,
                    NormalizedEmail nvarchar(320) NOT NULL,
                    DisplayName nvarchar(80) NULL,
                    PasswordHash nvarchar(1000) NULL,
                    EmailConfirmedAtUtc datetimeoffset NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    UpdatedAtUtc datetimeoffset NULL,
                    LastSignedInAtUtc datetimeoffset NULL
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Users_NormalizedEmail'
                    AND object_id = OBJECT_ID(N'users.Users'))
            BEGIN
                CREATE UNIQUE INDEX IX_Users_NormalizedEmail
                ON users.Users (NormalizedEmail);
            END;

            IF OBJECT_ID(N'users.UserTokens', N'U') IS NULL
            BEGIN
                CREATE TABLE users.UserTokens
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_UserTokens PRIMARY KEY,
                    UserId uniqueidentifier NOT NULL,
                    Purpose nvarchar(80) NOT NULL,
                    TokenHash nvarchar(128) NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    ExpiresAtUtc datetimeoffset NOT NULL,
                    ConsumedAtUtc datetimeoffset NULL,
                    CONSTRAINT FK_UserTokens_Users_UserId
                        FOREIGN KEY (UserId) REFERENCES users.Users (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_UserTokens_UserId_Purpose_TokenHash'
                    AND object_id = OBJECT_ID(N'users.UserTokens'))
            BEGIN
                CREATE INDEX IX_UserTokens_UserId_Purpose_TokenHash
                ON users.UserTokens (UserId, Purpose, TokenHash);
            END;

            IF OBJECT_ID(N'users.UserSessions', N'U') IS NULL
            BEGIN
                CREATE TABLE users.UserSessions
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_UserSessions PRIMARY KEY,
                    UserId uniqueidentifier NOT NULL,
                    TokenHash nvarchar(128) NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    ExpiresAtUtc datetimeoffset NOT NULL,
                    RevokedAtUtc datetimeoffset NULL,
                    CONSTRAINT FK_UserSessions_Users_UserId
                        FOREIGN KEY (UserId) REFERENCES users.Users (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_UserSessions_TokenHash'
                    AND object_id = OBJECT_ID(N'users.UserSessions'))
            BEGIN
                CREATE UNIQUE INDEX IX_UserSessions_TokenHash
                ON users.UserSessions (TokenHash);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'users.UserSessions', N'U') IS NOT NULL
                DROP TABLE users.UserSessions;

            IF OBJECT_ID(N'users.UserTokens', N'U') IS NOT NULL
                DROP TABLE users.UserTokens;

            IF OBJECT_ID(N'users.Users', N'U') IS NOT NULL
                DROP TABLE users.Users;
            """);
    }
}

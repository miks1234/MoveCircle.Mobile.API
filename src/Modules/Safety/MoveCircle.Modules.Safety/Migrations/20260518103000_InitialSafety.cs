using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Safety.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Safety.Migrations;

[DbContext(typeof(SafetyDbContext))]
[Migration("20260518103000_InitialSafety")]
public partial class InitialSafety : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'safety') IS NULL
                EXEC(N'CREATE SCHEMA safety');

            IF OBJECT_ID(N'safety.BuddyConnections', N'U') IS NULL
            BEGIN
                CREATE TABLE safety.BuddyConnections
                (
                    UserId uniqueidentifier NOT NULL,
                    BuddyUserId uniqueidentifier NOT NULL,
                    Status nvarchar(20) NOT NULL,
                    RequestedAtUtc datetimeoffset NOT NULL,
                    RespondedAtUtc datetimeoffset NULL,
                    CONSTRAINT PK_BuddyConnections PRIMARY KEY (UserId, BuddyUserId)
                );
            END;

            IF OBJECT_ID(N'safety.LocationShares', N'U') IS NULL
            BEGIN
                CREATE TABLE safety.LocationShares
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_LocationShares PRIMARY KEY,
                    OwnerUserId uniqueidentifier NOT NULL,
                    RecipientUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    ExpiresAtUtc datetimeoffset NOT NULL,
                    EndedAtUtc datetimeoffset NULL
                );
            END;

            IF OBJECT_ID(N'safety.LocationUpdates', N'U') IS NULL
            BEGIN
                CREATE TABLE safety.LocationUpdates
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_LocationUpdates PRIMARY KEY,
                    ShareId uniqueidentifier NOT NULL,
                    Latitude decimal(9, 6) NOT NULL,
                    Longitude decimal(9, 6) NOT NULL,
                    AccuracyMeters decimal(8, 2) NULL,
                    BatteryPercent int NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    CONSTRAINT FK_LocationUpdates_LocationShares_ShareId
                        FOREIGN KEY (ShareId) REFERENCES safety.LocationShares (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_BuddyConnections_BuddyUserId_Status'
                    AND object_id = OBJECT_ID(N'safety.BuddyConnections'))
                CREATE INDEX IX_BuddyConnections_BuddyUserId_Status
                ON safety.BuddyConnections (BuddyUserId, Status);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_LocationShares_OwnerUserId_ExpiresAtUtc'
                    AND object_id = OBJECT_ID(N'safety.LocationShares'))
                CREATE INDEX IX_LocationShares_OwnerUserId_ExpiresAtUtc
                ON safety.LocationShares (OwnerUserId, ExpiresAtUtc);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_LocationShares_RecipientUserId_ExpiresAtUtc'
                    AND object_id = OBJECT_ID(N'safety.LocationShares'))
                CREATE INDEX IX_LocationShares_RecipientUserId_ExpiresAtUtc
                ON safety.LocationShares (RecipientUserId, ExpiresAtUtc);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_LocationUpdates_ShareId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'safety.LocationUpdates'))
                CREATE INDEX IX_LocationUpdates_ShareId_CreatedAtUtc
                ON safety.LocationUpdates (ShareId, CreatedAtUtc DESC);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'safety.LocationUpdates', N'U') IS NOT NULL
                DROP TABLE safety.LocationUpdates;

            IF OBJECT_ID(N'safety.LocationShares', N'U') IS NOT NULL
                DROP TABLE safety.LocationShares;

            IF OBJECT_ID(N'safety.BuddyConnections', N'U') IS NOT NULL
                DROP TABLE safety.BuddyConnections;
            """);
    }
}

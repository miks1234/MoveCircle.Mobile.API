using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Advertising.Migrations;

[DbContext(typeof(AdvertisingDbContext))]
[Migration("20260518101000_InitialAdvertising")]
public partial class InitialAdvertising : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'advertising') IS NULL
                EXEC(N'CREATE SCHEMA advertising');

            IF OBJECT_ID(N'advertising.Advertisements', N'U') IS NULL
            BEGIN
                CREATE TABLE advertising.Advertisements
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Advertisements PRIMARY KEY,
                    Kind nvarchar(40) NOT NULL,
                    Status nvarchar(20) NOT NULL,
                    Title nvarchar(160) NOT NULL,
                    Description nvarchar(2000) NULL,
                    BusinessName nvarchar(160) NULL,
                    GroupId uniqueidentifier NULL,
                    EventId uniqueidentifier NULL,
                    OfferDetails nvarchar(1000) NULL,
                    RedemptionInstructions nvarchar(1000) NULL,
                    TargetActivities nvarchar(500) NULL,
                    StartsAtUtc datetimeoffset NOT NULL,
                    EndsAtUtc datetimeoffset NOT NULL,
                    ImageUrl nvarchar(1000) NULL,
                    ClickThroughUrl nvarchar(1000) NULL,
                    CreatedByUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    UpdatedAtUtc datetimeoffset NULL
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Advertisements_Status_Schedule'
                    AND object_id = OBJECT_ID(N'advertising.Advertisements'))
            BEGIN
                CREATE INDEX IX_Advertisements_Status_Schedule
                ON advertising.Advertisements (Status, StartsAtUtc, EndsAtUtc);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Advertisements_CreatedByUserId'
                    AND object_id = OBJECT_ID(N'advertising.Advertisements'))
            BEGIN
                CREATE INDEX IX_Advertisements_CreatedByUserId
                ON advertising.Advertisements (CreatedByUserId);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'advertising.Advertisements', N'U') IS NOT NULL
                DROP TABLE advertising.Advertisements;
            """);
    }
}

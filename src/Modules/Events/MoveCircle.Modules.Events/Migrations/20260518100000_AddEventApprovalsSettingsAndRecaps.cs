using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Events.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Events.Migrations;

[DbContext(typeof(EventsDbContext))]
[Migration("20260518100000_AddEventApprovalsSettingsAndRecaps")]
public partial class AddEventApprovalsSettingsAndRecaps : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'events.Events', N'ShowLocationBeforeJoin') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD ShowLocationBeforeJoin bit NOT NULL CONSTRAINT DF_Events_ShowLocationBeforeJoin DEFAULT 1;
            END;

            IF COL_LENGTH(N'events.Events', N'ShowRouteBeforeJoin') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD ShowRouteBeforeJoin bit NOT NULL CONSTRAINT DF_Events_ShowRouteBeforeJoin DEFAULT 1;
            END;

            IF COL_LENGTH(N'events.Events', N'ShowMediaBeforeJoin') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD ShowMediaBeforeJoin bit NOT NULL CONSTRAINT DF_Events_ShowMediaBeforeJoin DEFAULT 1;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapSummary') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapSummary nvarchar(4000) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapDistanceKilometers') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapDistanceKilometers decimal(8, 2) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapDurationMinutes') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapDurationMinutes int NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapCreatedAtUtc') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapCreatedAtUtc datetimeoffset NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapCreatedByUserId') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapCreatedByUserId uniqueidentifier NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RecapUpdatedAtUtc') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RecapUpdatedAtUtc datetimeoffset NULL;
            END;

            IF COL_LENGTH(N'events.EventParticipants', N'Status') IS NULL
            BEGIN
                ALTER TABLE events.EventParticipants
                ADD Status nvarchar(20) NOT NULL CONSTRAINT DF_EventParticipants_Status DEFAULT N'Active';
            END;

            IF COL_LENGTH(N'events.EventParticipants', N'RequestedAtUtc') IS NULL
            BEGIN
                ALTER TABLE events.EventParticipants
                ADD RequestedAtUtc datetimeoffset NOT NULL CONSTRAINT DF_EventParticipants_RequestedAtUtc DEFAULT SYSUTCDATETIME();

                UPDATE events.EventParticipants
                SET RequestedAtUtc = JoinedAtUtc;
            END;

            IF COL_LENGTH(N'events.EventParticipants', N'RespondedAtUtc') IS NULL
            BEGIN
                ALTER TABLE events.EventParticipants
                ADD RespondedAtUtc datetimeoffset NULL;
            END;

            IF COL_LENGTH(N'events.EventParticipants', N'RespondedByUserId') IS NULL
            BEGIN
                ALTER TABLE events.EventParticipants
                ADD RespondedByUserId uniqueidentifier NULL;
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_EventParticipants_EventId_Status'
                    AND object_id = OBJECT_ID(N'events.EventParticipants'))
            BEGIN
                CREATE INDEX IX_EventParticipants_EventId_Status
                ON events.EventParticipants (EventId, Status);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_EventParticipants_EventId_Status'
                    AND object_id = OBJECT_ID(N'events.EventParticipants'))
                DROP INDEX IX_EventParticipants_EventId_Status ON events.EventParticipants;

            IF COL_LENGTH(N'events.EventParticipants', N'RespondedByUserId') IS NOT NULL
                ALTER TABLE events.EventParticipants DROP COLUMN RespondedByUserId;

            IF COL_LENGTH(N'events.EventParticipants', N'RespondedAtUtc') IS NOT NULL
                ALTER TABLE events.EventParticipants DROP COLUMN RespondedAtUtc;

            IF COL_LENGTH(N'events.EventParticipants', N'RequestedAtUtc') IS NOT NULL
                ALTER TABLE events.EventParticipants DROP COLUMN RequestedAtUtc;

            IF COL_LENGTH(N'events.EventParticipants', N'Status') IS NOT NULL
                ALTER TABLE events.EventParticipants DROP COLUMN Status;

            IF COL_LENGTH(N'events.Events', N'RecapUpdatedAtUtc') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapUpdatedAtUtc;

            IF COL_LENGTH(N'events.Events', N'RecapCreatedByUserId') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapCreatedByUserId;

            IF COL_LENGTH(N'events.Events', N'RecapCreatedAtUtc') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapCreatedAtUtc;

            IF COL_LENGTH(N'events.Events', N'RecapDurationMinutes') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapDurationMinutes;

            IF COL_LENGTH(N'events.Events', N'RecapDistanceKilometers') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapDistanceKilometers;

            IF COL_LENGTH(N'events.Events', N'RecapSummary') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RecapSummary;

            IF COL_LENGTH(N'events.Events', N'ShowMediaBeforeJoin') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN ShowMediaBeforeJoin;

            IF COL_LENGTH(N'events.Events', N'ShowRouteBeforeJoin') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN ShowRouteBeforeJoin;

            IF COL_LENGTH(N'events.Events', N'ShowLocationBeforeJoin') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN ShowLocationBeforeJoin;
            """);
    }
}

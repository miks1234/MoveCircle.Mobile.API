using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveCircle.Modules.Events.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF SCHEMA_ID(N'events') IS NULL
                    EXEC(N'CREATE SCHEMA events');

                IF OBJECT_ID(N'events.Events', N'U') IS NULL
                BEGIN
                    CREATE TABLE events.Events
                    (
                        Id uniqueidentifier NOT NULL CONSTRAINT PK_Events PRIMARY KEY,
                        OrganizerId uniqueidentifier NOT NULL,
                        Title nvarchar(120) NOT NULL,
                        Description nvarchar(2000) NULL,
                        Visibility nvarchar(20) NOT NULL,
                        GroupId uniqueidentifier NULL,
                        LocationName nvarchar(160) NULL,
                        StartsAtUtc datetimeoffset NOT NULL,
                        EndsAtUtc datetimeoffset NOT NULL,
                        Capacity int NULL,
                        CreatedAtUtc datetimeoffset NOT NULL,
                        IsCancelled bit NOT NULL CONSTRAINT DF_Events_IsCancelled DEFAULT 0
                    );
                END;

                IF OBJECT_ID(N'events.EventParticipants', N'U') IS NULL
                BEGIN
                    CREATE TABLE events.EventParticipants
                    (
                        EventId uniqueidentifier NOT NULL,
                        UserId uniqueidentifier NOT NULL,
                        JoinedAtUtc datetimeoffset NOT NULL,
                        CONSTRAINT PK_EventParticipants PRIMARY KEY (EventId, UserId),
                        CONSTRAINT FK_EventParticipants_Events_EventId
                            FOREIGN KEY (EventId) REFERENCES events.Events (Id)
                            ON DELETE CASCADE
                    );
                END;

                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = N'IX_EventParticipants_UserId'
                        AND object_id = OBJECT_ID(N'events.EventParticipants'))
                BEGIN
                    CREATE INDEX IX_EventParticipants_UserId
                    ON events.EventParticipants (UserId);
                END;

                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE name = N'IX_Events_StartsAtUtc'
                        AND object_id = OBJECT_ID(N'events.Events'))
                BEGIN
                    CREATE INDEX IX_Events_StartsAtUtc
                    ON events.Events (StartsAtUtc);
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'events.EventParticipants', N'U') IS NOT NULL
                    DROP TABLE events.EventParticipants;

                IF OBJECT_ID(N'events.Events', N'U') IS NOT NULL
                    DROP TABLE events.Events;
                """);
        }
    }
}

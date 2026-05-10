using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Events.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Events.Migrations;

[DbContext(typeof(EventsDbContext))]
[Migration("20260510155000_AddEventMedia")]
public partial class AddEventMedia : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'events.EventMedia', N'U') IS NULL
            BEGIN
                CREATE TABLE events.EventMedia
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_EventMedia PRIMARY KEY,
                    EventId uniqueidentifier NOT NULL,
                    BlobName nvarchar(500) NOT NULL,
                    MediaType nvarchar(20) NOT NULL,
                    FileName nvarchar(260) NOT NULL,
                    ContentType nvarchar(100) NOT NULL,
                    Length bigint NOT NULL,
                    CreatedByUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    CONSTRAINT FK_EventMedia_Events_EventId
                        FOREIGN KEY (EventId) REFERENCES events.Events (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_EventMedia_EventId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'events.EventMedia'))
            BEGIN
                CREATE INDEX IX_EventMedia_EventId_CreatedAtUtc
                ON events.EventMedia (EventId, CreatedAtUtc DESC);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'events.EventMedia', N'U') IS NOT NULL
                DROP TABLE events.EventMedia;
            """);
    }
}

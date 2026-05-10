using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Events.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Events.Migrations;

[DbContext(typeof(EventsDbContext))]
[Migration("20260510145500_AddEventRouteDetails")]
public partial class AddEventRouteDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'events.Events', N'StartingLocationName') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD StartingLocationName nvarchar(160) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'StartingLatitude') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD StartingLatitude decimal(9, 6) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'StartingLongitude') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD StartingLongitude decimal(9, 6) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'StartingLocationAddress') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD StartingLocationAddress nvarchar(300) NULL;
            END;

            IF COL_LENGTH(N'events.Events', N'RouteGeoJson') IS NULL
            BEGIN
                ALTER TABLE events.Events
                ADD RouteGeoJson nvarchar(max) NULL;
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'events.Events', N'RouteGeoJson') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN RouteGeoJson;

            IF COL_LENGTH(N'events.Events', N'StartingLocationAddress') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN StartingLocationAddress;

            IF COL_LENGTH(N'events.Events', N'StartingLongitude') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN StartingLongitude;

            IF COL_LENGTH(N'events.Events', N'StartingLatitude') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN StartingLatitude;

            IF COL_LENGTH(N'events.Events', N'StartingLocationName') IS NOT NULL
                ALTER TABLE events.Events DROP COLUMN StartingLocationName;
            """);
    }
}

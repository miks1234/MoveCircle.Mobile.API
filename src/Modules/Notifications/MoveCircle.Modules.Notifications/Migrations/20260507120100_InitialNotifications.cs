using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Notifications.Migrations;

[DbContext(typeof(NotificationsDbContext))]
[Migration("20260507120100_InitialNotifications")]
public partial class InitialNotifications : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'notifications') IS NULL
                EXEC(N'CREATE SCHEMA notifications');

            IF OBJECT_ID(N'notifications.Notifications', N'U') IS NULL
            BEGIN
                CREATE TABLE notifications.Notifications
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
                    RecipientId uniqueidentifier NOT NULL,
                    Type nvarchar(64) NOT NULL,
                    Title nvarchar(140) NOT NULL,
                    Body nvarchar(500) NOT NULL,
                    DeepLink nvarchar(500) NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    ReadAtUtc datetimeoffset NULL
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Notifications_RecipientId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'notifications.Notifications'))
            BEGIN
                CREATE INDEX IX_Notifications_RecipientId_CreatedAtUtc
                ON notifications.Notifications (RecipientId, CreatedAtUtc DESC);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Notifications_RecipientId_ReadAtUtc'
                    AND object_id = OBJECT_ID(N'notifications.Notifications'))
            BEGIN
                CREATE INDEX IX_Notifications_RecipientId_ReadAtUtc
                ON notifications.Notifications (RecipientId, ReadAtUtc);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'notifications.Notifications', N'U') IS NOT NULL
                DROP TABLE notifications.Notifications;
            """);
    }
}

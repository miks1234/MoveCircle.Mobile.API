using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Notifications.Migrations;

[DbContext(typeof(NotificationsDbContext))]
[Migration("20260518104000_AddNotificationDeliveriesAndPushDevices")]
public partial class AddNotificationDeliveriesAndPushDevices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'notifications.NotificationDeliveries', N'U') IS NULL
            BEGIN
                CREATE TABLE notifications.NotificationDeliveries
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_NotificationDeliveries PRIMARY KEY,
                    NotificationId uniqueidentifier NOT NULL,
                    Channel nvarchar(20) NOT NULL,
                    Destination nvarchar(500) NULL,
                    Status nvarchar(20) NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    SentAtUtc datetimeoffset NULL,
                    FailureReason nvarchar(1000) NULL,
                    CONSTRAINT FK_NotificationDeliveries_Notifications_NotificationId
                        FOREIGN KEY (NotificationId) REFERENCES notifications.Notifications (Id)
                        ON DELETE CASCADE
                );
            END;

            IF OBJECT_ID(N'notifications.PushDeviceRegistrations', N'U') IS NULL
            BEGIN
                CREATE TABLE notifications.PushDeviceRegistrations
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_PushDeviceRegistrations PRIMARY KEY,
                    UserId uniqueidentifier NOT NULL,
                    DeviceTokenHash nvarchar(128) NOT NULL,
                    DeviceToken nvarchar(2000) NOT NULL,
                    Platform nvarchar(40) NOT NULL,
                    RegisteredAtUtc datetimeoffset NOT NULL,
                    LastSeenAtUtc datetimeoffset NULL,
                    IsRevoked bit NOT NULL CONSTRAINT DF_PushDeviceRegistrations_IsRevoked DEFAULT 0
                );
            END;

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_NotificationDeliveries_NotificationId_Channel'
                    AND object_id = OBJECT_ID(N'notifications.NotificationDeliveries'))
                CREATE INDEX IX_NotificationDeliveries_NotificationId_Channel
                ON notifications.NotificationDeliveries (NotificationId, Channel);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_PushDeviceRegistrations_DeviceTokenHash'
                    AND object_id = OBJECT_ID(N'notifications.PushDeviceRegistrations'))
                CREATE UNIQUE INDEX IX_PushDeviceRegistrations_DeviceTokenHash
                ON notifications.PushDeviceRegistrations (DeviceTokenHash);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE name = N'IX_PushDeviceRegistrations_UserId_IsRevoked'
                    AND object_id = OBJECT_ID(N'notifications.PushDeviceRegistrations'))
                CREATE INDEX IX_PushDeviceRegistrations_UserId_IsRevoked
                ON notifications.PushDeviceRegistrations (UserId, IsRevoked);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'notifications.NotificationDeliveries', N'U') IS NOT NULL
                DROP TABLE notifications.NotificationDeliveries;

            IF OBJECT_ID(N'notifications.PushDeviceRegistrations', N'U') IS NOT NULL
                DROP TABLE notifications.PushDeviceRegistrations;
            """);
    }
}

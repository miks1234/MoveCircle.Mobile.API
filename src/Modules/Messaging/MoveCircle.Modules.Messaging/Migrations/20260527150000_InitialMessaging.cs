using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Messaging.Migrations;

[DbContext(typeof(MessagingDbContext))]
[Migration("20260527150000_InitialMessaging")]
public partial class InitialMessaging : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'messaging') IS NULL
                EXEC(N'CREATE SCHEMA messaging');

            IF OBJECT_ID(N'messaging.Conversations', N'U') IS NULL
            BEGIN
                CREATE TABLE messaging.Conversations
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Conversations PRIMARY KEY,
                    ParticipantOneUserId uniqueidentifier NOT NULL,
                    ParticipantTwoUserId uniqueidentifier NOT NULL,
                    RequestedByUserId uniqueidentifier NOT NULL,
                    RecipientUserId uniqueidentifier NOT NULL,
                    Status nvarchar(40) NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    RequestedAtUtc datetimeoffset NOT NULL,
                    ApprovedAtUtc datetimeoffset NULL,
                    ApprovedByUserId uniqueidentifier NULL,
                    RejectedAtUtc datetimeoffset NULL,
                    RejectedByUserId uniqueidentifier NULL,
                    LastMessageAtUtc datetimeoffset NULL,
                    CONSTRAINT CK_Conversations_Participants CHECK (ParticipantOneUserId <> ParticipantTwoUserId)
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'UX_Conversations_Participants'
                    AND object_id = OBJECT_ID(N'messaging.Conversations'))
            BEGIN
                CREATE UNIQUE INDEX UX_Conversations_Participants
                ON messaging.Conversations (ParticipantOneUserId, ParticipantTwoUserId);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Conversations_ParticipantOne_Status_LastMessageAtUtc'
                    AND object_id = OBJECT_ID(N'messaging.Conversations'))
            BEGIN
                CREATE INDEX IX_Conversations_ParticipantOne_Status_LastMessageAtUtc
                ON messaging.Conversations (ParticipantOneUserId, Status, LastMessageAtUtc DESC);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Conversations_ParticipantTwo_Status_LastMessageAtUtc'
                    AND object_id = OBJECT_ID(N'messaging.Conversations'))
            BEGIN
                CREATE INDEX IX_Conversations_ParticipantTwo_Status_LastMessageAtUtc
                ON messaging.Conversations (ParticipantTwoUserId, Status, LastMessageAtUtc DESC);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Conversations_Recipient_Status_RequestedAtUtc'
                    AND object_id = OBJECT_ID(N'messaging.Conversations'))
            BEGIN
                CREATE INDEX IX_Conversations_Recipient_Status_RequestedAtUtc
                ON messaging.Conversations (RecipientUserId, Status, RequestedAtUtc DESC);
            END;

            IF OBJECT_ID(N'messaging.Messages', N'U') IS NULL
            BEGIN
                CREATE TABLE messaging.Messages
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
                    ConversationId uniqueidentifier NOT NULL,
                    SenderUserId uniqueidentifier NOT NULL,
                    Body nvarchar(4000) NOT NULL,
                    SentAtUtc datetimeoffset NOT NULL,
                    CONSTRAINT FK_Messages_Conversations_ConversationId
                        FOREIGN KEY (ConversationId) REFERENCES messaging.Conversations (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Messages_ConversationId_SentAtUtc'
                    AND object_id = OBJECT_ID(N'messaging.Messages'))
            BEGIN
                CREATE INDEX IX_Messages_ConversationId_SentAtUtc
                ON messaging.Messages (ConversationId, SentAtUtc DESC);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Messages_SenderUserId_SentAtUtc'
                    AND object_id = OBJECT_ID(N'messaging.Messages'))
            BEGIN
                CREATE INDEX IX_Messages_SenderUserId_SentAtUtc
                ON messaging.Messages (SenderUserId, SentAtUtc DESC);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'messaging.Messages', N'U') IS NOT NULL
                DROP TABLE messaging.Messages;

            IF OBJECT_ID(N'messaging.Conversations', N'U') IS NOT NULL
                DROP TABLE messaging.Conversations;
            """);
    }
}

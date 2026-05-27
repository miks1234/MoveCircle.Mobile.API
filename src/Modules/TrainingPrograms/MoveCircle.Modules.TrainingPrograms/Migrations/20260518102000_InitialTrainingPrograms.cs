using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.TrainingPrograms.Migrations;

[DbContext(typeof(TrainingProgramsDbContext))]
[Migration("20260518102000_InitialTrainingPrograms")]
public partial class InitialTrainingPrograms : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF SCHEMA_ID(N'training') IS NULL
                EXEC(N'CREATE SCHEMA training');

            IF OBJECT_ID(N'training.TrainingPrograms', N'U') IS NULL
            BEGIN
                CREATE TABLE training.TrainingPrograms
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_TrainingPrograms PRIMARY KEY,
                    Title nvarchar(160) NOT NULL,
                    Description nvarchar(2000) NULL,
                    Activity nvarchar(40) NOT NULL,
                    Visibility nvarchar(20) NOT NULL,
                    GroupId uniqueidentifier NULL,
                    GoalRaceName nvarchar(160) NULL,
                    GoalRaceDate datetimeoffset NULL,
                    StartsAtUtc datetimeoffset NOT NULL,
                    EndsAtUtc datetimeoffset NOT NULL,
                    Capacity int NULL,
                    WeeklySchedule nvarchar(4000) NULL,
                    CreatedByUserId uniqueidentifier NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    IsCancelled bit NOT NULL CONSTRAINT DF_TrainingPrograms_IsCancelled DEFAULT 0
                );
            END;

            IF OBJECT_ID(N'training.TrainingProgramMembers', N'U') IS NULL
            BEGIN
                CREATE TABLE training.TrainingProgramMembers
                (
                    ProgramId uniqueidentifier NOT NULL,
                    UserId uniqueidentifier NOT NULL,
                    Status nvarchar(20) NOT NULL,
                    RequestedAtUtc datetimeoffset NOT NULL,
                    JoinedAtUtc datetimeoffset NULL,
                    RespondedAtUtc datetimeoffset NULL,
                    RespondedByUserId uniqueidentifier NULL,
                    CONSTRAINT PK_TrainingProgramMembers PRIMARY KEY (ProgramId, UserId),
                    CONSTRAINT FK_TrainingProgramMembers_TrainingPrograms_ProgramId
                        FOREIGN KEY (ProgramId) REFERENCES training.TrainingPrograms (Id)
                        ON DELETE CASCADE
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_TrainingPrograms_Activity_StartsAtUtc'
                    AND object_id = OBJECT_ID(N'training.TrainingPrograms'))
            BEGIN
                CREATE INDEX IX_TrainingPrograms_Activity_StartsAtUtc
                ON training.TrainingPrograms (Activity, StartsAtUtc);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_TrainingPrograms_CreatedByUserId'
                    AND object_id = OBJECT_ID(N'training.TrainingPrograms'))
            BEGIN
                CREATE INDEX IX_TrainingPrograms_CreatedByUserId
                ON training.TrainingPrograms (CreatedByUserId);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_TrainingProgramMembers_UserId_Status'
                    AND object_id = OBJECT_ID(N'training.TrainingProgramMembers'))
            BEGIN
                CREATE INDEX IX_TrainingProgramMembers_UserId_Status
                ON training.TrainingProgramMembers (UserId, Status);
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_TrainingProgramMembers_ProgramId_Status'
                    AND object_id = OBJECT_ID(N'training.TrainingProgramMembers'))
            BEGIN
                CREATE INDEX IX_TrainingProgramMembers_ProgramId_Status
                ON training.TrainingProgramMembers (ProgramId, Status);
            END;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'training.TrainingProgramMembers', N'U') IS NOT NULL
                DROP TABLE training.TrainingProgramMembers;

            IF OBJECT_ID(N'training.TrainingPrograms', N'U') IS NOT NULL
                DROP TABLE training.TrainingPrograms;
            """);
    }
}

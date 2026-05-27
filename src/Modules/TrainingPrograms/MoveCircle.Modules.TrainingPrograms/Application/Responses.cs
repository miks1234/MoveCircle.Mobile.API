using MoveCircle.Modules.TrainingPrograms.Domain;

namespace MoveCircle.Modules.TrainingPrograms.Application;

public sealed record TrainingProgramResponse(
    Guid Id,
    string Title,
    string? Description,
    TrainingActivity Activity,
    TrainingProgramVisibility Visibility,
    Guid? GroupId,
    string? GoalRaceName,
    DateTimeOffset? GoalRaceDate,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int? Capacity,
    int MemberCount,
    string? WeeklySchedule,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    bool IsCancelled);

public sealed record TrainingProgramJoinResponse(
    Guid ProgramId,
    Guid UserId,
    TrainingProgramMemberStatus Status,
    string Message);

public sealed record TrainingProgramMemberResponse(
    Guid ProgramId,
    Guid UserId,
    TrainingProgramMemberStatus Status,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? JoinedAtUtc,
    DateTimeOffset? RespondedAtUtc,
    Guid? RespondedByUserId);

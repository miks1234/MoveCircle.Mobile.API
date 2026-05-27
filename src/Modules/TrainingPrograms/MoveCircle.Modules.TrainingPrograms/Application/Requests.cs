using MoveCircle.Modules.TrainingPrograms.Domain;

namespace MoveCircle.Modules.TrainingPrograms.Application;

public sealed record CreateTrainingProgramRequest(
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
    string? WeeklySchedule);

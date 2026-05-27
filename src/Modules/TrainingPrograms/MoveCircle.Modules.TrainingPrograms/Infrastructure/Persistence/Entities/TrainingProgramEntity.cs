namespace MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;

public sealed class TrainingProgramEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Activity { get; set; } = string.Empty;
    public string Visibility { get; set; } = string.Empty;
    public Guid? GroupId { get; set; }
    public string? GoalRaceName { get; set; }
    public DateTimeOffset? GoalRaceDate { get; set; }
    public DateTimeOffset StartsAtUtc { get; set; }
    public DateTimeOffset EndsAtUtc { get; set; }
    public int? Capacity { get; set; }
    public string? WeeklySchedule { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public bool IsCancelled { get; set; }
    public ICollection<TrainingProgramMemberEntity> Members { get; set; } = new List<TrainingProgramMemberEntity>();
}

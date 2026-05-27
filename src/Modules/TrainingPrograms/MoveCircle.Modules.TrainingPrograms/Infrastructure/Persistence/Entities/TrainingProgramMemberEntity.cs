namespace MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;

public sealed class TrainingProgramMemberEntity
{
    public Guid ProgramId { get; set; }
    public Guid UserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset RequestedAtUtc { get; set; }
    public DateTimeOffset? JoinedAtUtc { get; set; }
    public DateTimeOffset? RespondedAtUtc { get; set; }
    public Guid? RespondedByUserId { get; set; }
    public TrainingProgramEntity Program { get; set; } = null!;
}

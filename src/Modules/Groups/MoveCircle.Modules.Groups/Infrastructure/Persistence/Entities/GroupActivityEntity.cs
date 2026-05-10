namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

public sealed class GroupActivityEntity
{
    public Guid GroupId { get; set; }

    public string Activity { get; set; } = string.Empty;

    public GroupEntity Group { get; set; } = null!;
}

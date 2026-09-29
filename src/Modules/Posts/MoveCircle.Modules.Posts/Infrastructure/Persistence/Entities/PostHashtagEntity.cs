namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostHashtagEntity
{
    public Guid PostId { get; set; }

    public string Tag { get; set; } = string.Empty;

    public PostEntity Post { get; set; } = null!;
}

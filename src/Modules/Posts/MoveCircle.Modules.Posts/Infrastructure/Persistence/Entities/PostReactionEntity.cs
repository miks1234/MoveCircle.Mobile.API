namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostReactionEntity
{
    public Guid PostId { get; set; }

    public Guid UserId { get; set; }

    public string ReactionType { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public PostEntity Post { get; set; } = null!;
}

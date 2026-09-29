namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostMentionEntity
{
    public Guid PostId { get; set; }

    public Guid MentionedUserId { get; set; }

    public PostEntity Post { get; set; } = null!;
}

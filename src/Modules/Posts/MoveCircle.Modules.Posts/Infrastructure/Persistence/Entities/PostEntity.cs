namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostEntity
{
    public Guid Id { get; set; }

    public Guid AuthorId { get; set; }

    public string Body { get; set; } = string.Empty;

    public string Visibility { get; set; } = "Public";

    public Guid? GroupId { get; set; }

    public Guid? EventId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }

    public ICollection<PostCommentEntity> Comments { get; set; } = new List<PostCommentEntity>();

    public ICollection<PostReactionEntity> Reactions { get; set; } = new List<PostReactionEntity>();

    public ICollection<PostMediaEntity> Media { get; set; } = new List<PostMediaEntity>();

    public ICollection<PostMentionEntity> Mentions { get; set; } = new List<PostMentionEntity>();

    public ICollection<PostHashtagEntity> Hashtags { get; set; } = new List<PostHashtagEntity>();
}

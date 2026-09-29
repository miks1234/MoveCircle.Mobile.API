namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostCommentEntity
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public Guid AuthorId { get; set; }

    public string Body { get; set; } = string.Empty;

    public string? MentionedUserIdsJson { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }

    public PostEntity Post { get; set; } = null!;
}

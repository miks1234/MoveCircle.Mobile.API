namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostEntity
{
    public Guid Id { get; set; }

    public Guid AuthorId { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public bool IsDeleted { get; set; }
}

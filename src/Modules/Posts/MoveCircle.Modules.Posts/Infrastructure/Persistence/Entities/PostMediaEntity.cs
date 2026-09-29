namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

public sealed class PostMediaEntity
{
    public Guid Id { get; set; }

    public Guid PostId { get; set; }

    public string BlobName { get; set; } = string.Empty;

    public string MediaType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long Length { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public PostEntity Post { get; set; } = null!;
}

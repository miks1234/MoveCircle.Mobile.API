namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;

public sealed class EventMediaEntity
{
    public Guid Id { get; set; }

    public Guid EventId { get; set; }

    public string BlobName { get; set; } = string.Empty;

    public string MediaType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long Length { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public EventEntity Event { get; set; } = null!;
}

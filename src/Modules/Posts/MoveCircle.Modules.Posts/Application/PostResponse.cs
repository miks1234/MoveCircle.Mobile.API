namespace MoveCircle.Modules.Posts.Application;

public sealed record PostResponse(
    Guid Id,
    Guid AuthorId,
    string Body,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    bool IsDeleted,
    bool IsFavoredInFeed);

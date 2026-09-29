using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Application;

public sealed record PostResponse(
    Guid Id,
    Guid AuthorId,
    string Body,
    PostVisibility Visibility,
    Guid? GroupId,
    Guid? EventId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    bool IsDeleted,
    bool IsFavoredInFeed,
    IReadOnlyCollection<string> Hashtags,
    IReadOnlyCollection<Guid> MentionedUserIds,
    IReadOnlyCollection<PostMediaResponse> Media,
    PostEngagementSummaryResponse Engagement,
    PostReactionType? CurrentUserReaction);

public sealed record PostCommentResponse(
    Guid Id,
    Guid PostId,
    Guid AuthorId,
    string Body,
    IReadOnlyCollection<Guid> MentionedUserIds,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record PostMediaResponse(
    Guid Id,
    Guid PostId,
    string MediaType,
    string FileName,
    string ContentType,
    long Length,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    string Url);

public sealed record PostEngagementSummaryResponse(
    int CommentCount,
    int ReactionCount,
    IReadOnlyCollection<PostReactionCountResponse> ReactionCounts);

public sealed record PostReactionCountResponse(
    PostReactionType ReactionType,
    int Count);

public sealed record PostMediaFile(
    Stream Content,
    string FileName,
    string ContentType);

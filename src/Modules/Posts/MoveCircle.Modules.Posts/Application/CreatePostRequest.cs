using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Application;

public sealed record CreatePostRequest(
    string Body,
    PostVisibility? Visibility = null,
    Guid? GroupId = null,
    Guid? EventId = null,
    IReadOnlyCollection<Guid>? MentionedUserIds = null,
    IReadOnlyCollection<string>? Hashtags = null);

public sealed record CreatePostCommentRequest(
    string Body,
    IReadOnlyCollection<Guid>? MentionedUserIds = null);

public sealed record UpsertPostReactionRequest(PostReactionType ReactionType);

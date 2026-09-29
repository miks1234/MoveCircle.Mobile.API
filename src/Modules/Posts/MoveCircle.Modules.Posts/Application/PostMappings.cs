using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Application;

internal static class PostMappings
{
    public static PostResponse ToResponse(this Post post, bool isFavoredInFeed = false)
    {
        return new PostResponse(
            post.Id,
            post.AuthorId,
            post.Body,
            post.Visibility,
            post.GroupId,
            post.EventId,
            post.CreatedAtUtc,
            post.UpdatedAtUtc,
            post.IsDeleted,
            isFavoredInFeed,
            [],
            [],
            [],
            new PostEngagementSummaryResponse(0, 0, []),
            null);
    }
}

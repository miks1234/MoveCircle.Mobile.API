using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Application;

internal static class PostMappings
{
    public static PostResponse ToResponse(this Post post)
    {
        return new PostResponse(
            post.Id,
            post.AuthorId,
            post.Body,
            post.CreatedAtUtc,
            post.UpdatedAtUtc,
            post.IsDeleted);
    }
}

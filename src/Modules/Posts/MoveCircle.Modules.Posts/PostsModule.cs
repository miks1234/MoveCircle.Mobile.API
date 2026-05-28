using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Domain;
using MoveCircle.SharedKernel.Time;
using MoveCircle.SharedKernel.Users;

namespace MoveCircle.Modules.Posts;

public static class PostsModule
{
    public static IEndpointRouteBuilder MapPostsModule(this IEndpointRouteBuilder endpoints)
    {
        var posts = endpoints.MapGroup("/api/v1/posts")
            .WithTags("Posts")
            .RequireAuthorization();

        posts.MapGet("/", ListPostsAsync);
        posts.MapGet("/{id:guid}", GetPostByIdAsync);
        posts.MapPost("/", CreatePostAsync);

        return endpoints;
    }

    private static async Task<IResult> ListPostsAsync(
        ClaimsPrincipal user,
        IPostRepository repository,
        IUserFollowReader followReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var followedAuthorIds = await followReader.GetFollowingIdsAsync(userId, cancellationToken);
        var favoredAuthorIds = followedAuthorIds
            .Append(userId)
            .ToHashSet();

        var posts = await repository.ListFeedAsync(userId, followedAuthorIds, cancellationToken);
        return Results.Ok(posts.Select(post => post.ToResponse(favoredAuthorIds.Contains(post.AuthorId))));
    }

    private static async Task<IResult> GetPostByIdAsync(
        Guid id,
        IPostRepository repository,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetByIdAsync(id, cancellationToken);
        return post is null ? Results.NotFound() : Results.Ok(post.ToResponse());
    }

    private static async Task<IResult> CreatePostAsync(
        CreatePostRequest request,
        ClaimsPrincipal user,
        IPostRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            var post = Post.Create(userId, request.Body, clock.UtcNow);

            await repository.AddAsync(post, cancellationToken);

            return Results.Created($"/api/v1/posts/{post.Id}", post.ToResponse());
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["post"] = [exception.Message]
            });
        }
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

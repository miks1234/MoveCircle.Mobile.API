using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Domain;
using MoveCircle.Modules.Posts.Infrastructure;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Posts;

public static class PostsModule
{
    public static IServiceCollection AddPostsModule(this IServiceCollection services)
    {
        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IPostRepository, SqlPostRepository>();
        services.AddSingleton<ISqlDatabaseInitializer, PostsDatabaseInitializer>();

        return services;
    }

    public static IEndpointRouteBuilder MapPostsModule(this IEndpointRouteBuilder endpoints)
    {
        var posts = endpoints.MapGroup("/api/v1/posts")
            .WithTags("Posts");

        posts.MapGet("/", ListPostsAsync);
        posts.MapGet("/{id:guid}", GetPostByIdAsync);
        posts.MapPost("/", CreatePostAsync);

        return endpoints;
    }

    private static async Task<IResult> ListPostsAsync(
        IPostRepository repository,
        CancellationToken cancellationToken)
    {
        var posts = await repository.ListAsync(cancellationToken);
        return Results.Ok(posts.Select(post => post.ToResponse()));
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
        IPostRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        try
        {
            var post = Post.Create(request.AuthorId, request.Body, clock.UtcNow);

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
}

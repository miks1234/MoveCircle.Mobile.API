using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Domain;
using MoveCircle.Modules.Posts.Infrastructure.Persistence;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure;

internal sealed class EfPostRepository : IPostRepository
{
    private readonly PostsDbContext dbContext;

    public EfPostRepository(PostsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Post>> ListFeedAsync(
        Guid currentUserId,
        IReadOnlyCollection<Guid> followedAuthorIds,
        CancellationToken cancellationToken)
    {
        var priorityAuthorIds = followedAuthorIds
            .Where(id => id != Guid.Empty)
            .Append(currentUserId)
            .Distinct()
            .ToArray();

        var posts = await dbContext.Posts
            .AsNoTracking()
            .Where(post => !post.IsDeleted)
            .OrderByDescending(post => priorityAuthorIds.Contains(post.AuthorId))
            .ThenByDescending(post => post.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return posts.Select(ToDomain).ToArray();
    }

    public async Task<Post?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var post = await dbContext.Posts
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && !candidate.IsDeleted, cancellationToken);

        return post is null ? null : ToDomain(post);
    }

    public async Task AddAsync(Post post, CancellationToken cancellationToken)
    {
        dbContext.Posts.Add(ToEntity(post));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static PostEntity ToEntity(Post post)
    {
        return new PostEntity
        {
            Id = post.Id,
            AuthorId = post.AuthorId,
            Body = post.Body,
            Visibility = post.Visibility.ToString(),
            GroupId = post.GroupId,
            EventId = post.EventId,
            CreatedAtUtc = post.CreatedAtUtc,
            UpdatedAtUtc = post.UpdatedAtUtc,
            IsDeleted = post.IsDeleted
        };
    }

    private static Post ToDomain(PostEntity entity)
    {
        return Post.Rehydrate(
            entity.Id,
            entity.AuthorId,
            entity.Body,
            Enum.Parse<PostVisibility>(entity.Visibility),
            entity.GroupId,
            entity.EventId,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc,
            entity.IsDeleted);
    }
}

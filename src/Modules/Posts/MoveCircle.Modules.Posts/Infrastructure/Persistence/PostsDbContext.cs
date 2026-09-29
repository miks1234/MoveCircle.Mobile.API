using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence;

public sealed class PostsDbContext : DbContext
{
    public PostsDbContext(DbContextOptions<PostsDbContext> options)
        : base(options)
    {
    }

    public DbSet<PostEntity> Posts => Set<PostEntity>();

    public DbSet<PostCommentEntity> PostComments => Set<PostCommentEntity>();

    public DbSet<PostReactionEntity> PostReactions => Set<PostReactionEntity>();

    public DbSet<PostMediaEntity> PostMedia => Set<PostMediaEntity>();

    public DbSet<PostMentionEntity> PostMentions => Set<PostMentionEntity>();

    public DbSet<PostHashtagEntity> PostHashtags => Set<PostHashtagEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("posts");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PostsDbContext).Assembly);
    }
}

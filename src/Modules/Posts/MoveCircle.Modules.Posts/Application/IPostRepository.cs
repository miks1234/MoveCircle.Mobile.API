using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Application;

public interface IPostRepository
{
    Task<IReadOnlyCollection<Post>> ListFeedAsync(
        Guid currentUserId,
        IReadOnlyCollection<Guid> followedAuthorIds,
        CancellationToken cancellationToken);

    Task<Post?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Post post, CancellationToken cancellationToken);
}

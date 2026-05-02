using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Posts.Domain;

public sealed class Post : Entity<Guid>
{
    private const int MaxBodyLength = 2_000;

    private Post(
        Guid id,
        Guid authorId,
        string body,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        AuthorId = authorId;
        Body = body;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid AuthorId { get; }

    public string Body { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public static Post Create(Guid authorId, string body, DateTimeOffset createdAtUtc)
    {
        if (authorId == Guid.Empty)
        {
            throw new ArgumentException("Author id is required.", nameof(authorId));
        }

        body = NormalizeBody(body);

        return new Post(Guid.CreateVersion7(), authorId, body, createdAtUtc);
    }

    internal static Post Rehydrate(
        Guid id,
        Guid authorId,
        string body,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? updatedAtUtc,
        bool isDeleted)
    {
        return new Post(id, authorId, body, createdAtUtc)
        {
            UpdatedAtUtc = updatedAtUtc,
            IsDeleted = isDeleted
        };
    }

    public void Edit(string body, DateTimeOffset updatedAtUtc)
    {
        Body = NormalizeBody(body);
        UpdatedAtUtc = updatedAtUtc;
    }

    public void Delete(DateTimeOffset updatedAtUtc)
    {
        IsDeleted = true;
        UpdatedAtUtc = updatedAtUtc;
    }

    private static string NormalizeBody(string body)
    {
        body = body.Trim();

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Post body is required.", nameof(body));
        }

        if (body.Length > MaxBodyLength)
        {
            throw new ArgumentException($"Post body cannot exceed {MaxBodyLength} characters.", nameof(body));
        }

        return body;
    }
}

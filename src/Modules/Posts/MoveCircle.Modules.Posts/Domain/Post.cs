using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Posts.Domain;

public sealed class Post : Entity<Guid>
{
    private const int MaxBodyLength = 2_000;

    private Post(
        Guid id,
        Guid authorId,
        string body,
        PostVisibility visibility,
        Guid? groupId,
        Guid? eventId,
        DateTimeOffset createdAtUtc)
        : base(id)
    {
        AuthorId = authorId;
        Body = body;
        Visibility = visibility;
        GroupId = groupId;
        EventId = eventId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid AuthorId { get; }

    public string Body { get; private set; }

    public PostVisibility Visibility { get; }

    public Guid? GroupId { get; }

    public Guid? EventId { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public bool IsDeleted { get; private set; }

    public static Post Create(
        Guid authorId,
        string body,
        DateTimeOffset createdAtUtc,
        PostVisibility visibility = PostVisibility.Public,
        Guid? groupId = null,
        Guid? eventId = null)
    {
        if (authorId == Guid.Empty)
        {
            throw new ArgumentException("Author id is required.", nameof(authorId));
        }

        body = NormalizeBody(body);
        ValidateVisibility(visibility, groupId, eventId);

        return new Post(Guid.CreateVersion7(), authorId, body, visibility, groupId, eventId, createdAtUtc);
    }

    internal static Post Rehydrate(
        Guid id,
        Guid authorId,
        string body,
        PostVisibility visibility,
        Guid? groupId,
        Guid? eventId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? updatedAtUtc,
        bool isDeleted)
    {
        return new Post(id, authorId, body, visibility, groupId, eventId, createdAtUtc)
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

    private static void ValidateVisibility(PostVisibility visibility, Guid? groupId, Guid? eventId)
    {
        if (visibility is PostVisibility.Group && groupId is null)
        {
            throw new ArgumentException("Group visibility requires a group id.", nameof(groupId));
        }

        if (visibility is PostVisibility.Event && eventId is null)
        {
            throw new ArgumentException("Event visibility requires an event id.", nameof(eventId));
        }

        if (visibility is not PostVisibility.Group && groupId is not null)
        {
            throw new ArgumentException("Group id can only be used with group visibility.", nameof(groupId));
        }

        if (visibility is not PostVisibility.Event && eventId is not null)
        {
            throw new ArgumentException("Event id can only be used with event visibility.", nameof(eventId));
        }
    }
}

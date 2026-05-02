using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Notifications.Domain;

public sealed class Notification : Entity<Guid>
{
    private const int MaxBodyLength = 500;
    private const int MaxDeepLinkLength = 500;
    private const int MaxTitleLength = 140;
    private const int MaxTypeLength = 64;

    private Notification(
        Guid id,
        Guid recipientId,
        string type,
        string title,
        string body,
        string? deepLink,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? readAtUtc)
        : base(id)
    {
        RecipientId = recipientId;
        Type = type;
        Title = title;
        Body = body;
        DeepLink = deepLink;
        CreatedAtUtc = createdAtUtc;
        ReadAtUtc = readAtUtc;
    }

    public Guid RecipientId { get; }

    public string Type { get; }

    public string Title { get; }

    public string Body { get; }

    public string? DeepLink { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset? ReadAtUtc { get; }

    public static Notification Create(
        Guid recipientId,
        string type,
        string title,
        string body,
        string? deepLink,
        DateTimeOffset createdAtUtc)
    {
        if (recipientId == Guid.Empty)
        {
            throw new ArgumentException("Recipient id is required.", nameof(recipientId));
        }

        return new Notification(
            Guid.CreateVersion7(),
            recipientId,
            NormalizeRequired(type, nameof(type), MaxTypeLength),
            NormalizeRequired(title, nameof(title), MaxTitleLength),
            NormalizeRequired(body, nameof(body), MaxBodyLength),
            NormalizeOptional(deepLink, nameof(deepLink), MaxDeepLinkLength),
            createdAtUtc,
            readAtUtc: null);
    }

    internal static Notification Rehydrate(
        Guid id,
        Guid recipientId,
        string type,
        string title,
        string body,
        string? deepLink,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? readAtUtc)
    {
        return new Notification(id, recipientId, type, title, body, deepLink, createdAtUtc, readAtUtc);
    }

    private static string NormalizeRequired(string value, string parameterName, int maxLength)
    {
        value = value.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{parameterName} is required.", parameterName);
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return value;
    }

    private static string? NormalizeOptional(string? value, string parameterName, int maxLength)
    {
        value = value?.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return value;
    }
}

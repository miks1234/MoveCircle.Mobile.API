namespace MoveCircle.Modules.Events.Application;

public sealed record EventMediaResponse(
    Guid Id,
    Guid EventId,
    string MediaType,
    string FileName,
    string ContentType,
    long Length,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    string Url);

public sealed record EventMediaFile(
    Stream Content,
    string FileName,
    string ContentType);

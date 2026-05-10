namespace MoveCircle.Modules.Groups.Application;

public sealed record GroupProfileImageDetails(
    Guid GroupId,
    string FileName,
    string ContentType,
    long Length,
    DateTimeOffset UpdatedAtUtc);

public sealed record GroupProfileImageFile(
    Stream Content,
    string FileName,
    string ContentType);

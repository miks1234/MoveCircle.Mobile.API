namespace MoveCircle.Modules.Users.Application;

public sealed record ProfileImageDetails(
    Guid UserId,
    string FileName,
    string ContentType,
    long Length,
    DateTimeOffset UpdatedAtUtc);

public sealed record ProfileImageFile(
    Stream Content,
    string FileName,
    string ContentType);

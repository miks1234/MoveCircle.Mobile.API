namespace MoveCircle.Modules.Posts.Application;

public sealed record CreatePostRequest(
    Guid AuthorId,
    string Body);

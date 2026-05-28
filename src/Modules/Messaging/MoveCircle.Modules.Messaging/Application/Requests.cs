namespace MoveCircle.Modules.Messaging.Application;

public sealed record StartChatRequest(
    Guid RecipientUserId,
    string Body);

public sealed record SendChatMessageRequest(string Body);

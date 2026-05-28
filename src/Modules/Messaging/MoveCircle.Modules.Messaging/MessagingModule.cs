using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Messaging.Application;
using MoveCircle.Modules.Messaging.Domain;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;
using MoveCircle.SharedKernel.Users;

namespace MoveCircle.Modules.Messaging;

public static class MessagingModule
{
    private const int MaxMessageLength = 4_000;

    public static IEndpointRouteBuilder MapMessagingModule(this IEndpointRouteBuilder endpoints)
    {
        var chats = endpoints.MapGroup("/api/v1/chats")
            .WithTags("Chats")
            .RequireAuthorization();

        chats.MapGet("/conversations", ListConversationsAsync);
        chats.MapPost("/conversations", StartConversationAsync);
        chats.MapGet("/conversations/{id:guid}/messages", ListMessagesAsync);
        chats.MapPost("/conversations/{id:guid}/messages", SendMessageAsync);
        chats.MapGet("/message-requests", ListMessageRequestsAsync);
        chats.MapPost("/message-requests/{id:guid}/approve", ApproveMessageRequestAsync);
        chats.MapPost("/message-requests/{id:guid}/reject", RejectMessageRequestAsync);

        return endpoints;
    }

    private static async Task<IResult> ListConversationsAsync(
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var rejected = ChatConversationStatus.Rejected.ToString();
        var conversations = await dbContext.Conversations
            .AsNoTracking()
            .Where(conversation =>
                conversation.Status != rejected &&
                (conversation.ParticipantOneUserId == userId || conversation.ParticipantTwoUserId == userId))
            .OrderByDescending(conversation => conversation.LastMessageAtUtc ?? conversation.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(await ToConversationResponsesAsync(conversations, userId, dbContext, cancellationToken));
    }

    private static async Task<IResult> ListMessageRequestsAsync(
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var pending = ChatConversationStatus.PendingApproval.ToString();
        var conversations = await dbContext.Conversations
            .AsNoTracking()
            .Where(conversation => conversation.RecipientUserId == userId && conversation.Status == pending)
            .OrderByDescending(conversation => conversation.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(await ToConversationResponsesAsync(conversations, userId, dbContext, cancellationToken));
    }

    private static async Task<IResult> StartConversationAsync(
        StartChatRequest request,
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        IUserFollowReader followReader,
        IUserDirectoryReader userDirectoryReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (request.RecipientUserId == Guid.Empty || request.RecipientUserId == userId)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["recipientUserId"] = ["Recipient user id must be another app user."]
            });
        }

        if (!TryNormalizeBody(request.Body, out var body, out var validationProblem))
        {
            return validationProblem;
        }

        if (!await userDirectoryReader.ExistsAsync(request.RecipientUserId, cancellationToken))
        {
            return Results.NotFound();
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var (participantOneUserId, participantTwoUserId) = GetParticipantPair(userId, request.RecipientUserId);
        var conversation = await dbContext.Conversations.SingleOrDefaultAsync(
            candidate =>
                candidate.ParticipantOneUserId == participantOneUserId &&
                candidate.ParticipantTwoUserId == participantTwoUserId,
            cancellationToken);

        var now = clock.UtcNow;
        var canStartDirectly = await followReader.IsFollowingAsync(
            userId,
            request.RecipientUserId,
            cancellationToken);

        if (conversation is null)
        {
            conversation = new ChatConversationEntity
            {
                Id = Guid.CreateVersion7(),
                ParticipantOneUserId = participantOneUserId,
                ParticipantTwoUserId = participantTwoUserId,
                RequestedByUserId = userId,
                RecipientUserId = request.RecipientUserId,
                Status = canStartDirectly
                    ? ChatConversationStatus.Active.ToString()
                    : ChatConversationStatus.PendingApproval.ToString(),
                CreatedAtUtc = now,
                RequestedAtUtc = now,
                ApprovedAtUtc = canStartDirectly ? now : null,
                ApprovedByUserId = canStartDirectly ? userId : null,
                LastMessageAtUtc = now
            };

            var message = AddMessage(dbContext, conversation, userId, body, now);
            dbContext.Conversations.Add(conversation);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Created(
                $"/api/v1/chats/conversations/{conversation.Id}",
                ToConversationResponse(conversation, userId, message));
        }

        if (conversation.Status == ChatConversationStatus.Active.ToString())
        {
            var message = AddMessage(dbContext, conversation, userId, body, now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Ok(ToConversationResponse(conversation, userId, message));
        }

        if (conversation.Status == ChatConversationStatus.PendingApproval.ToString())
        {
            if (!canStartDirectly)
            {
                return Results.Conflict(new
                {
                    Message = conversation.RequestedByUserId == userId
                        ? "Message request is still waiting for approval."
                        : "Approve the message request before sending a reply.",
                    Conversation = ToConversationResponse(conversation, userId, lastMessage: null)
                });
            }

            ActivateConversation(conversation, userId, now);
            var message = AddMessage(dbContext, conversation, userId, body, now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Results.Ok(ToConversationResponse(conversation, userId, message));
        }

        conversation.RequestedByUserId = userId;
        conversation.RecipientUserId = request.RecipientUserId;
        conversation.Status = canStartDirectly
            ? ChatConversationStatus.Active.ToString()
            : ChatConversationStatus.PendingApproval.ToString();
        conversation.RequestedAtUtc = now;
        conversation.ApprovedAtUtc = canStartDirectly ? now : null;
        conversation.ApprovedByUserId = canStartDirectly ? userId : null;
        conversation.RejectedAtUtc = null;
        conversation.RejectedByUserId = null;

        var restartedMessage = AddMessage(dbContext, conversation, userId, body, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.Ok(ToConversationResponse(conversation, userId, restartedMessage));
    }

    private static async Task<IResult> ListMessagesAsync(
        Guid id,
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (conversation is null)
        {
            return Results.NotFound();
        }

        if (!IsParticipant(conversation, userId))
        {
            return Results.Forbid();
        }

        var messages = await dbContext.Messages
            .AsNoTracking()
            .Where(message => message.ConversationId == id)
            .OrderByDescending(message => message.SentAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        messages.Reverse();
        return Results.Ok(messages.Select(ToMessageResponse));
    }

    private static async Task<IResult> SendMessageAsync(
        Guid id,
        SendChatMessageRequest request,
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (!TryNormalizeBody(request.Body, out var body, out var validationProblem))
        {
            return validationProblem;
        }

        var conversation = await dbContext.Conversations.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        if (conversation is null)
        {
            return Results.NotFound();
        }

        if (!IsParticipant(conversation, userId))
        {
            return Results.Forbid();
        }

        if (conversation.Status != ChatConversationStatus.Active.ToString())
        {
            return Results.Conflict(new
            {
                Message = conversation.Status == ChatConversationStatus.PendingApproval.ToString()
                    ? "Message request must be approved before messages can be sent."
                    : "Conversation is not active."
            });
        }

        var now = clock.UtcNow;
        var message = AddMessage(dbContext, conversation, userId, body, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created(
            $"/api/v1/chats/conversations/{id}/messages/{message.Id}",
            ToMessageResponse(message));
    }

    private static Task<IResult> ApproveMessageRequestAsync(
        Guid id,
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return DecideMessageRequestAsync(
            id,
            user,
            approve: true,
            dbContext,
            clock,
            cancellationToken);
    }

    private static Task<IResult> RejectMessageRequestAsync(
        Guid id,
        ClaimsPrincipal user,
        MessagingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return DecideMessageRequestAsync(
            id,
            user,
            approve: false,
            dbContext,
            clock,
            cancellationToken);
    }

    private static async Task<IResult> DecideMessageRequestAsync(
        Guid id,
        ClaimsPrincipal user,
        bool approve,
        MessagingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var conversation = await dbContext.Conversations.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        if (conversation is null)
        {
            return Results.NotFound();
        }

        if (conversation.RecipientUserId != userId)
        {
            return Results.Forbid();
        }

        if (conversation.Status != ChatConversationStatus.PendingApproval.ToString())
        {
            return Results.Conflict(new { Message = "Conversation does not have a pending message request." });
        }

        var now = clock.UtcNow;
        if (approve)
        {
            ActivateConversation(conversation, userId, now);
            await dbContext.SaveChangesAsync(cancellationToken);

            var lastMessage = await GetLastMessageAsync(conversation.Id, dbContext, cancellationToken);
            return Results.Ok(ToConversationResponse(conversation, userId, lastMessage));
        }

        conversation.Status = ChatConversationStatus.Rejected.ToString();
        conversation.RejectedAtUtc = now;
        conversation.RejectedByUserId = userId;
        conversation.ApprovedAtUtc = null;
        conversation.ApprovedByUserId = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IReadOnlyCollection<ChatConversationResponse>> ToConversationResponsesAsync(
        IReadOnlyCollection<ChatConversationEntity> conversations,
        Guid currentUserId,
        MessagingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (conversations.Count == 0)
        {
            return [];
        }

        var conversationIds = conversations.Select(conversation => conversation.Id).ToArray();
        var messages = await dbContext.Messages
            .AsNoTracking()
            .Where(message => conversationIds.Contains(message.ConversationId))
            .OrderByDescending(message => message.SentAtUtc)
            .ToListAsync(cancellationToken);

        var lastMessageByConversation = messages
            .GroupBy(message => message.ConversationId)
            .ToDictionary(group => group.Key, group => group.First());

        return conversations
            .Select(conversation =>
            {
                lastMessageByConversation.TryGetValue(conversation.Id, out var lastMessage);
                return ToConversationResponse(conversation, currentUserId, lastMessage);
            })
            .ToArray();
    }

    private static Task<ChatMessageEntity?> GetLastMessageAsync(
        Guid conversationId,
        MessagingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        return dbContext.Messages
            .AsNoTracking()
            .Where(message => message.ConversationId == conversationId)
            .OrderByDescending(message => message.SentAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static ChatMessageEntity AddMessage(
        MessagingDbContext dbContext,
        ChatConversationEntity conversation,
        Guid senderUserId,
        string body,
        DateTimeOffset sentAtUtc)
    {
        var message = new ChatMessageEntity
        {
            Id = Guid.CreateVersion7(),
            ConversationId = conversation.Id,
            SenderUserId = senderUserId,
            Body = body,
            SentAtUtc = sentAtUtc,
            Conversation = conversation
        };

        conversation.LastMessageAtUtc = sentAtUtc;
        conversation.Messages.Add(message);
        dbContext.Messages.Add(message);

        return message;
    }

    private static void ActivateConversation(
        ChatConversationEntity conversation,
        Guid approvedByUserId,
        DateTimeOffset approvedAtUtc)
    {
        conversation.Status = ChatConversationStatus.Active.ToString();
        conversation.ApprovedAtUtc = approvedAtUtc;
        conversation.ApprovedByUserId = approvedByUserId;
        conversation.RejectedAtUtc = null;
        conversation.RejectedByUserId = null;
    }

    private static ChatConversationResponse ToConversationResponse(
        ChatConversationEntity entity,
        Guid currentUserId,
        ChatMessageEntity? lastMessage)
    {
        var status = Enum.Parse<ChatConversationStatus>(entity.Status);
        return new ChatConversationResponse(
            entity.Id,
            GetOtherUserId(entity, currentUserId),
            [entity.ParticipantOneUserId, entity.ParticipantTwoUserId],
            status,
            entity.RequestedByUserId,
            entity.RecipientUserId,
            entity.CreatedAtUtc,
            entity.RequestedAtUtc,
            entity.ApprovedAtUtc,
            entity.RejectedAtUtc,
            entity.LastMessageAtUtc,
            lastMessage?.Body,
            status is ChatConversationStatus.PendingApproval && entity.RecipientUserId == currentUserId,
            status is ChatConversationStatus.PendingApproval && entity.RequestedByUserId == currentUserId);
    }

    private static ChatMessageResponse ToMessageResponse(ChatMessageEntity entity)
    {
        return new ChatMessageResponse(
            entity.Id,
            entity.ConversationId,
            entity.SenderUserId,
            entity.Body,
            entity.SentAtUtc);
    }

    private static (Guid ParticipantOneUserId, Guid ParticipantTwoUserId) GetParticipantPair(
        Guid userId,
        Guid otherUserId)
    {
        return userId.CompareTo(otherUserId) <= 0
            ? (userId, otherUserId)
            : (otherUserId, userId);
    }

    private static Guid GetOtherUserId(ChatConversationEntity conversation, Guid currentUserId)
    {
        return conversation.ParticipantOneUserId == currentUserId
            ? conversation.ParticipantTwoUserId
            : conversation.ParticipantOneUserId;
    }

    private static bool IsParticipant(ChatConversationEntity conversation, Guid userId)
    {
        return conversation.ParticipantOneUserId == userId ||
            conversation.ParticipantTwoUserId == userId;
    }

    private static bool TryNormalizeBody(
        string body,
        out string normalizedBody,
        out IResult validationProblem)
    {
        normalizedBody = body?.Trim() ?? string.Empty;
        validationProblem = Results.Empty;

        if (string.IsNullOrWhiteSpace(normalizedBody))
        {
            validationProblem = Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = ["Message body is required."]
            });
            return false;
        }

        if (normalizedBody.Length > MaxMessageLength)
        {
            validationProblem = Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["body"] = [$"Message body cannot exceed {MaxMessageLength} characters."]
            });
            return false;
        }

        return true;
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

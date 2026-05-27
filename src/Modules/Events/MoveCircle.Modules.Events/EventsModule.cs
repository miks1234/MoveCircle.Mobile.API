using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Domain;
using MoveCircle.SharedKernel.Groups;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Events;

public static class EventsModule
{
    public static IEndpointRouteBuilder MapEventsModule(this IEndpointRouteBuilder endpoints)
    {
        var events = endpoints.MapGroup("/api/v1/events")
            .WithTags("Events")
            .RequireAuthorization();

        events.MapGet("/", ListEventsAsync);
        events.MapGet("/{id:guid}", GetEventByIdAsync);
        events.MapGet("/{id:guid}/media", ListEventMediaAsync);
        events.MapGet("/{id:guid}/media/{mediaId:guid}", GetEventMediaAsync);
        events.MapGet("/{id:guid}/join-requests", ListJoinRequestsAsync);
        events.MapGet("/{id:guid}/recap", GetEventRecapAsync);
        events.MapPost("/", CreateEventAsync);
        events.MapPost("/{id:guid}/media", UploadEventMediaAsync)
            .Accepts<IFormFile>("multipart/form-data")
            .DisableAntiforgery();
        events.MapPost("/{id:guid}/join", JoinEventAsync);
        events.MapPost("/{id:guid}/join-requests/{userId:guid}/approve", ApproveJoinRequestAsync);
        events.MapPost("/{id:guid}/join-requests/{userId:guid}/reject", RejectJoinRequestAsync);
        events.MapPut("/{id:guid}/recap", UpsertEventRecapAsync);

        return endpoints;
    }

    private static async Task<IResult> ListEventsAsync(
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var events = await repository.ListAsync(cancellationToken);
        var responses = new List<EventResponse>();

        foreach (var appEvent in events)
        {
            responses.Add(await ToResponseAsync(appEvent, userId, repository, groupMembershipReader, cancellationToken));
        }

        return Results.Ok(responses);
    }

    private static async Task<IResult> GetEventByIdAsync(
        Guid id,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        return appEvent is null
            ? Results.NotFound()
            : Results.Ok(await ToResponseAsync(appEvent, userId, repository, groupMembershipReader, cancellationToken));
    }

    private static async Task<IResult> CreateEventAsync(
        CreateEventRequest request,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (request.Visibility is EventVisibility.Group &&
            request.GroupId is Guid groupId &&
            !await groupMembershipReader.IsAdminAsync(groupId, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        try
        {
            var appEvent = Event.Create(
                userId,
                request.Title,
                request.Description,
                request.Visibility,
                request.GroupId,
                request.LocationName,
                request.StartingLocation?.ToDomain(),
                request.RouteGeoJson,
                request.SensitiveDetails?.ShowLocationBeforeJoin,
                request.SensitiveDetails?.ShowRouteBeforeJoin,
                request.SensitiveDetails?.ShowMediaBeforeJoin,
                request.StartsAtUtc,
                request.EndsAtUtc,
                request.Capacity,
                clock.UtcNow);

            await repository.AddAsync(appEvent, cancellationToken);

            return Results.Created($"/api/v1/events/{appEvent.Id}", appEvent.ToResponse(canViewProtectedDetails: true));
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["event"] = [exception.Message]
            });
        }
    }

    private static async Task<IResult> JoinEventAsync(
        Guid id,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        if (appEvent.Visibility is EventVisibility.Group &&
            appEvent.GroupId is Guid groupId &&
            appEvent.OrganizerId != userId &&
            !await groupMembershipReader.IsActiveMemberAsync(groupId, userId, cancellationToken))
        {
            return Results.Forbid();
        }

        var result = await repository.JoinAsync(id, userId, clock.UtcNow, cancellationToken);

            return result switch
        {
            EventJoinResult.Success => Results.Ok(new JoinEventResponse(
                id,
                userId,
                EventParticipantStatus.Active,
                "You have joined the event.")),
            EventJoinResult.PendingApproval => Results.Ok(new JoinEventResponse(
                id,
                userId,
                EventParticipantStatus.Pending,
                "Join request submitted for approval.")),
            EventJoinResult.NotFound => Results.NotFound(),
            EventJoinResult.AlreadyJoined => Results.Conflict(new { Message = "User has already joined this event." }),
            EventJoinResult.AlreadyPendingApproval => Results.Conflict(new { Message = "User already has a pending join request for this event." }),
            EventJoinResult.CapacityReached => Results.Conflict(new { Message = "Event capacity has been reached." }),
            EventJoinResult.Cancelled => Results.Conflict(new { Message = "Event has been cancelled." }),
            _ => Results.BadRequest()
        };
    }

    private static async Task<IResult> ListJoinRequestsAsync(
        Guid id,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        var authorizationProblem = await ValidateEventManagerAsync(
            id,
            user,
            repository,
            groupMembershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        return Results.Ok(await repository.ListJoinRequestsAsync(id, cancellationToken));
    }

    private static async Task<IResult> ApproveJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var authorizationProblem = await ValidateEventManagerAsync(
            id,
            user,
            repository,
            groupMembershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        var result = await repository.ApproveJoinRequestAsync(id, userId, actorUserId, clock.UtcNow, cancellationToken);
        return ToDecisionResult(result);
    }

    private static async Task<IResult> RejectJoinRequestAsync(
        Guid id,
        Guid userId,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var authorizationProblem = await ValidateEventManagerAsync(
            id,
            user,
            repository,
            groupMembershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        var result = await repository.RejectJoinRequestAsync(id, userId, actorUserId, clock.UtcNow, cancellationToken);
        return ToDecisionResult(result);
    }

    private static async Task<IResult> UpsertEventRecapAsync(
        Guid id,
        UpsertEventRecapRequest request,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var actorUserId))
        {
            return Results.Unauthorized();
        }

        var authorizationProblem = await ValidateEventManagerAsync(
            id,
            user,
            repository,
            groupMembershipReader,
            cancellationToken);

        if (authorizationProblem is not null)
        {
            return authorizationProblem;
        }

        var result = await repository.UpsertRecapAsync(
            id,
            actorUserId,
            request.Summary,
            request.DistanceKilometers,
            request.DurationMinutes,
            clock.UtcNow,
            cancellationToken);

        return result switch
        {
            EventJoinDecisionResult.Success => Results.NoContent(),
            EventJoinDecisionResult.RequestNotFound => Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["recap"] = ["Recap summary is required and cannot exceed 4000 characters."]
            }),
            _ => ToDecisionResult(result)
        };
    }

    private static async Task<IResult> GetEventRecapAsync(
        Guid id,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        if (!CanViewEventMedia(appEvent, await CanViewProtectedEventDetailsAsync(appEvent, userId, repository, groupMembershipReader, cancellationToken)))
        {
            return Results.Forbid();
        }

        var response = appEvent.ToResponse(canViewProtectedDetails: true).Recap;
        return response is null ? Results.NotFound() : Results.Ok(response);
    }

    private static async Task<IResult> UploadEventMediaAsync(
        Guid id,
        IFormFile file,
        ClaimsPrincipal user,
        IEventRepository repository,
        IEventMediaService mediaService,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        if (!await CanManageEventMediaAsync(appEvent, userId, groupMembershipReader, cancellationToken))
        {
            return Results.Forbid();
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var media = await mediaService.UploadAsync(
                id,
                userId,
                file.FileName,
                file.ContentType,
                file.Length,
                stream,
                cancellationToken);

            return media is null
                ? Results.NotFound()
                : Results.Created(media.Url, media);
        }
        catch (MediaValidationException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [exception.Key] = exception.Errors.ToArray()
            });
        }
    }

    private static async Task<IResult> ListEventMediaAsync(
        Guid id,
        ClaimsPrincipal user,
        IEventRepository repository,
        IEventMediaService mediaService,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        var canViewProtectedDetails = await CanViewProtectedEventDetailsAsync(appEvent, userId, repository, groupMembershipReader, cancellationToken);
        if (!CanViewEventMedia(appEvent, canViewProtectedDetails))
        {
            return Results.Forbid();
        }

        return Results.Ok(await mediaService.ListAsync(id, cancellationToken));
    }

    private static async Task<IResult> GetEventMediaAsync(
        Guid id,
        Guid mediaId,
        ClaimsPrincipal user,
        IEventRepository repository,
        IEventMediaService mediaService,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        var canViewProtectedDetails = await CanViewProtectedEventDetailsAsync(appEvent, userId, repository, groupMembershipReader, cancellationToken);
        if (!CanViewEventMedia(appEvent, canViewProtectedDetails))
        {
            return Results.Forbid();
        }

        var file = await mediaService.GetAsync(id, mediaId, cancellationToken);
        return file is null
            ? Results.NotFound()
            : Results.File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    private static async Task<EventResponse> ToResponseAsync(
        Event appEvent,
        Guid userId,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        var canViewRouteDetails = await CanViewProtectedEventDetailsAsync(
            appEvent,
            userId,
            repository,
            groupMembershipReader,
            cancellationToken);

        return appEvent.ToResponse(canViewRouteDetails);
    }

    private static async Task<bool> CanViewProtectedEventDetailsAsync(
        Event appEvent,
        Guid userId,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (appEvent.Visibility is EventVisibility.Public ||
            appEvent.OrganizerId == userId ||
            await repository.IsParticipantAsync(appEvent.Id, userId, cancellationToken))
        {
            return true;
        }

        if (appEvent.Visibility is EventVisibility.Group &&
            appEvent.GroupId is Guid groupId &&
            await groupMembershipReader.IsActiveMemberAsync(groupId, userId, cancellationToken))
        {
            return true;
        }

        return false;
    }

    private static async Task<bool> CanManageEventMediaAsync(
        Event appEvent,
        Guid userId,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (appEvent.OrganizerId == userId)
        {
            return true;
        }

        return appEvent.Visibility is EventVisibility.Group &&
            appEvent.GroupId is Guid groupId &&
            await groupMembershipReader.IsAdminAsync(groupId, userId, cancellationToken);
    }

    private static bool CanViewEventMedia(Event appEvent, bool canViewProtectedDetails)
    {
        return appEvent.ShowMediaBeforeJoin || canViewProtectedDetails;
    }

    private static async Task<IResult?> ValidateEventManagerAsync(
        Guid eventId,
        ClaimsPrincipal user,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var appEvent = await repository.GetByIdAsync(eventId, cancellationToken);
        if (appEvent is null)
        {
            return Results.NotFound();
        }

        if (await CanManageEventMediaAsync(appEvent, userId, groupMembershipReader, cancellationToken))
        {
            return null;
        }

        return Results.Forbid();
    }

    private static IResult ToDecisionResult(EventJoinDecisionResult result)
    {
        return result switch
        {
            EventJoinDecisionResult.Success => Results.NoContent(),
            EventJoinDecisionResult.NotFound => Results.NotFound(),
            EventJoinDecisionResult.Forbidden => Results.Forbid(),
            EventJoinDecisionResult.RequestNotFound => Results.NotFound(),
            EventJoinDecisionResult.AlreadyJoined => Results.Conflict(new { Message = "User has already joined this event." }),
            _ => Results.BadRequest()
        };
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

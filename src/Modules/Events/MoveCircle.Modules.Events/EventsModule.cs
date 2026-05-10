using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Domain;
using MoveCircle.SharedKernel.Groups;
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
        events.MapPost("/", CreateEventAsync);
        events.MapPost("/{id:guid}/join", JoinEventAsync);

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
                request.StartsAtUtc,
                request.EndsAtUtc,
                request.Capacity,
                clock.UtcNow);

            await repository.AddAsync(appEvent, cancellationToken);

            return Results.Created($"/api/v1/events/{appEvent.Id}", appEvent.ToResponse(canViewRouteDetails: true));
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
            EventJoinResult.Success => Results.NoContent(),
            EventJoinResult.NotFound => Results.NotFound(),
            EventJoinResult.AlreadyJoined => Results.Conflict(new { Message = "User has already joined this event." }),
            EventJoinResult.CapacityReached => Results.Conflict(new { Message = "Event capacity has been reached." }),
            EventJoinResult.Cancelled => Results.Conflict(new { Message = "Event has been cancelled." }),
            _ => Results.BadRequest()
        };
    }

    private static async Task<EventResponse> ToResponseAsync(
        Event appEvent,
        Guid userId,
        IEventRepository repository,
        IGroupMembershipReader groupMembershipReader,
        CancellationToken cancellationToken)
    {
        var canViewRouteDetails = await CanViewRouteDetailsAsync(
            appEvent,
            userId,
            repository,
            groupMembershipReader,
            cancellationToken);

        return appEvent.ToResponse(canViewRouteDetails);
    }

    private static async Task<bool> CanViewRouteDetailsAsync(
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

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

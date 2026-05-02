using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Domain;
using MoveCircle.Modules.Events.Infrastructure;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Events;

public static class EventsModule
{
    public static IServiceCollection AddEventsModule(this IServiceCollection services)
    {
        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IEventRepository, SqlEventRepository>();
        services.AddSingleton<ISqlDatabaseInitializer, EventsDatabaseInitializer>();

        return services;
    }

    public static IEndpointRouteBuilder MapEventsModule(this IEndpointRouteBuilder endpoints)
    {
        var events = endpoints.MapGroup("/api/v1/events")
            .WithTags("Events");

        events.MapGet("/", ListEventsAsync);
        events.MapGet("/{id:guid}", GetEventByIdAsync);
        events.MapPost("/", CreateEventAsync);
        events.MapPost("/{id:guid}/join", JoinEventAsync);

        return endpoints;
    }

    private static async Task<IResult> ListEventsAsync(
        IEventRepository repository,
        CancellationToken cancellationToken)
    {
        var events = await repository.ListAsync(cancellationToken);
        return Results.Ok(events.Select(appEvent => appEvent.ToResponse()));
    }

    private static async Task<IResult> GetEventByIdAsync(
        Guid id,
        IEventRepository repository,
        CancellationToken cancellationToken)
    {
        var appEvent = await repository.GetByIdAsync(id, cancellationToken);
        return appEvent is null ? Results.NotFound() : Results.Ok(appEvent.ToResponse());
    }

    private static async Task<IResult> CreateEventAsync(
        CreateEventRequest request,
        IEventRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        try
        {
            var appEvent = Event.Create(
                request.OrganizerId,
                request.Title,
                request.Description,
                request.Visibility,
                request.GroupId,
                request.LocationName,
                request.StartsAtUtc,
                request.EndsAtUtc,
                request.Capacity,
                clock.UtcNow);

            await repository.AddAsync(appEvent, cancellationToken);

            return Results.Created($"/api/v1/events/{appEvent.Id}", appEvent.ToResponse());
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
        JoinEventRequest request,
        IEventRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (request.UserId == Guid.Empty)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["userId"] = ["User id is required."]
            });
        }

        var result = await repository.JoinAsync(id, request.UserId, clock.UtcNow, cancellationToken);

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
}

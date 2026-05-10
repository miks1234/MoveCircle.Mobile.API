using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Domain;
using MoveCircle.Modules.Events.Infrastructure.Persistence;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Events.Infrastructure;

internal sealed class EfEventRepository : IEventRepository
{
    private readonly EventsDbContext dbContext;

    public EfEventRepository(EventsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Event>> ListAsync(CancellationToken cancellationToken)
    {
        var events = await dbContext.Events
            .AsNoTracking()
            .Where(appEvent => !appEvent.IsCancelled)
            .OrderBy(appEvent => appEvent.StartsAtUtc)
            .Select(appEvent => new
            {
                Event = appEvent,
                ParticipantCount = appEvent.Participants.Count
            })
            .ToListAsync(cancellationToken);

        return events.Select(row => ToDomain(row.Event, row.ParticipantCount)).ToArray();
    }

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var appEvent = await dbContext.Events
            .AsNoTracking()
            .Where(candidate => candidate.Id == id && !candidate.IsCancelled)
            .Select(candidate => new
            {
                Event = candidate,
                ParticipantCount = candidate.Participants.Count
            })
            .SingleOrDefaultAsync(cancellationToken);

        return appEvent is null ? null : ToDomain(appEvent.Event, appEvent.ParticipantCount);
    }

    public async Task AddAsync(Event appEvent, CancellationToken cancellationToken)
    {
        dbContext.Events.Add(ToEntity(appEvent));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> IsParticipantAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return dbContext.EventParticipants.AnyAsync(
            participant => participant.EventId == eventId && participant.UserId == userId,
            cancellationToken);
    }

    public async Task<EventJoinResult> JoinAsync(
        Guid eventId,
        Guid userId,
        DateTimeOffset joinedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var appEvent = await dbContext.Events
            .Include(candidate => candidate.Participants)
            .SingleOrDefaultAsync(candidate => candidate.Id == eventId, cancellationToken);

        if (appEvent is null)
        {
            return EventJoinResult.NotFound;
        }

        if (appEvent.IsCancelled)
        {
            return EventJoinResult.Cancelled;
        }

        if (appEvent.Participants.Any(participant => participant.UserId == userId))
        {
            return EventJoinResult.AlreadyJoined;
        }

        if (appEvent.Capacity is not null && appEvent.Participants.Count >= appEvent.Capacity.Value)
        {
            return EventJoinResult.CapacityReached;
        }

        appEvent.Participants.Add(new EventParticipantEntity
        {
            EventId = eventId,
            UserId = userId,
            JoinedAtUtc = joinedAtUtc
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return EventJoinResult.Success;
    }

    private static EventEntity ToEntity(Event appEvent)
    {
        return new EventEntity
        {
            Id = appEvent.Id,
            OrganizerId = appEvent.OrganizerId,
            Title = appEvent.Title,
            Description = appEvent.Description,
            Visibility = appEvent.Visibility.ToString(),
            GroupId = appEvent.GroupId,
            LocationName = appEvent.LocationName,
            StartingLocationName = appEvent.StartingLocation?.Name,
            StartingLatitude = appEvent.StartingLocation?.Latitude,
            StartingLongitude = appEvent.StartingLocation?.Longitude,
            StartingLocationAddress = appEvent.StartingLocation?.Address,
            RouteGeoJson = appEvent.RouteGeoJson,
            StartsAtUtc = appEvent.StartsAtUtc,
            EndsAtUtc = appEvent.EndsAtUtc,
            Capacity = appEvent.Capacity,
            CreatedAtUtc = appEvent.CreatedAtUtc,
            IsCancelled = appEvent.IsCancelled
        };
    }

    private static Event ToDomain(EventEntity entity, int participantCount)
    {
        return Event.Rehydrate(
            entity.Id,
            entity.OrganizerId,
            entity.Title,
            entity.Description,
            Enum.Parse<EventVisibility>(entity.Visibility),
            entity.GroupId,
            entity.LocationName,
            entity.StartingLocationName is null
                ? null
                : new EventLocation(
                    entity.StartingLocationName,
                    entity.StartingLatitude,
                    entity.StartingLongitude,
                    entity.StartingLocationAddress),
            entity.RouteGeoJson,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.Capacity,
            participantCount,
            entity.CreatedAtUtc,
            entity.IsCancelled);
    }
}

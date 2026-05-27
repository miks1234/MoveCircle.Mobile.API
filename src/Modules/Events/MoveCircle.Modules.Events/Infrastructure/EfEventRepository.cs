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
                ParticipantCount = appEvent.Participants.Count(participant => participant.Status == "Active")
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
                ParticipantCount = candidate.Participants.Count(participant => participant.Status == "Active")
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
            participant =>
                participant.EventId == eventId &&
                participant.UserId == userId &&
                participant.Status == EventParticipantStatus.Active.ToString(),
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

        var existingParticipant = appEvent.Participants.SingleOrDefault(participant => participant.UserId == userId);
        if (existingParticipant?.Status == EventParticipantStatus.Active.ToString())
        {
            return EventJoinResult.AlreadyJoined;
        }

        if (existingParticipant?.Status == EventParticipantStatus.Pending.ToString())
        {
            return EventJoinResult.AlreadyPendingApproval;
        }

        var status = appEvent.Visibility == EventVisibility.Private.ToString()
            ? EventParticipantStatus.Pending
            : EventParticipantStatus.Active;

        if (status is EventParticipantStatus.Active &&
            appEvent.Capacity is not null &&
            appEvent.Participants.Count(participant => participant.Status == EventParticipantStatus.Active.ToString()) >= appEvent.Capacity.Value)
        {
            return EventJoinResult.CapacityReached;
        }

        if (existingParticipant is null)
        {
            appEvent.Participants.Add(new EventParticipantEntity
            {
                EventId = eventId,
                UserId = userId,
                Status = status.ToString(),
                RequestedAtUtc = joinedAtUtc,
                JoinedAtUtc = joinedAtUtc
            });
        }
        else
        {
            existingParticipant.Status = status.ToString();
            existingParticipant.RequestedAtUtc = joinedAtUtc;
            existingParticipant.JoinedAtUtc = joinedAtUtc;
            existingParticipant.RespondedAtUtc = null;
            existingParticipant.RespondedByUserId = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return status is EventParticipantStatus.Pending
            ? EventJoinResult.PendingApproval
            : EventJoinResult.Success;
    }

    public async Task<IReadOnlyCollection<EventJoinRequestResponse>> ListJoinRequestsAsync(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var pending = EventParticipantStatus.Pending.ToString();
        var requests = await dbContext.EventParticipants
            .AsNoTracking()
            .Where(participant => participant.EventId == eventId && participant.Status == pending)
            .OrderBy(participant => participant.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return requests.Select(ToJoinRequestResponse).ToArray();
    }

    public Task<EventJoinDecisionResult> ApproveJoinRequestAsync(
        Guid eventId,
        Guid userId,
        Guid actorUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        return RespondToJoinRequestAsync(
            eventId,
            userId,
            actorUserId,
            EventParticipantStatus.Active,
            respondedAtUtc,
            cancellationToken);
    }

    public Task<EventJoinDecisionResult> RejectJoinRequestAsync(
        Guid eventId,
        Guid userId,
        Guid actorUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        return RespondToJoinRequestAsync(
            eventId,
            userId,
            actorUserId,
            EventParticipantStatus.Rejected,
            respondedAtUtc,
            cancellationToken);
    }

    public async Task<EventJoinDecisionResult> UpsertRecapAsync(
        Guid eventId,
        Guid actorUserId,
        string summary,
        decimal? distanceKilometers,
        int? durationMinutes,
        DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken)
    {
        var appEvent = await dbContext.Events.SingleOrDefaultAsync(
            candidate => candidate.Id == eventId && !candidate.IsCancelled,
            cancellationToken);

        if (appEvent is null)
        {
            return EventJoinDecisionResult.NotFound;
        }

        summary = summary.Trim();
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > 4000)
        {
            return EventJoinDecisionResult.RequestNotFound;
        }

        appEvent.RecapSummary = summary;
        appEvent.RecapDistanceKilometers = distanceKilometers;
        appEvent.RecapDurationMinutes = durationMinutes;
        appEvent.RecapCreatedAtUtc ??= updatedAtUtc;
        appEvent.RecapCreatedByUserId ??= actorUserId;
        appEvent.RecapUpdatedAtUtc = updatedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
        return EventJoinDecisionResult.Success;
    }

    private async Task<EventJoinDecisionResult> RespondToJoinRequestAsync(
        Guid eventId,
        Guid userId,
        Guid actorUserId,
        EventParticipantStatus decision,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var appEvent = await dbContext.Events
            .Include(candidate => candidate.Participants)
            .SingleOrDefaultAsync(candidate => candidate.Id == eventId && !candidate.IsCancelled, cancellationToken);

        if (appEvent is null)
        {
            return EventJoinDecisionResult.NotFound;
        }

        var participant = appEvent.Participants.SingleOrDefault(candidate => candidate.UserId == userId);
        if (participant?.Status == EventParticipantStatus.Active.ToString())
        {
            return EventJoinDecisionResult.AlreadyJoined;
        }

        if (participant?.Status != EventParticipantStatus.Pending.ToString())
        {
            return EventJoinDecisionResult.RequestNotFound;
        }

        if (decision is EventParticipantStatus.Active &&
            appEvent.Capacity is not null &&
            appEvent.Participants.Count(candidate => candidate.Status == EventParticipantStatus.Active.ToString()) >= appEvent.Capacity.Value)
        {
            return EventJoinDecisionResult.RequestNotFound;
        }

        participant.Status = decision.ToString();
        participant.RespondedAtUtc = respondedAtUtc;
        participant.RespondedByUserId = actorUserId;
        participant.JoinedAtUtc = respondedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return EventJoinDecisionResult.Success;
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
            ShowLocationBeforeJoin = appEvent.ShowLocationBeforeJoin,
            ShowRouteBeforeJoin = appEvent.ShowRouteBeforeJoin,
            ShowMediaBeforeJoin = appEvent.ShowMediaBeforeJoin,
            StartsAtUtc = appEvent.StartsAtUtc,
            EndsAtUtc = appEvent.EndsAtUtc,
            Capacity = appEvent.Capacity,
            CreatedAtUtc = appEvent.CreatedAtUtc,
            IsCancelled = appEvent.IsCancelled,
            RecapSummary = appEvent.RecapSummary,
            RecapDistanceKilometers = appEvent.RecapDistanceKilometers,
            RecapDurationMinutes = appEvent.RecapDurationMinutes,
            RecapCreatedAtUtc = appEvent.RecapCreatedAtUtc,
            RecapCreatedByUserId = appEvent.RecapCreatedByUserId,
            RecapUpdatedAtUtc = appEvent.RecapUpdatedAtUtc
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
            entity.ShowLocationBeforeJoin,
            entity.ShowRouteBeforeJoin,
            entity.ShowMediaBeforeJoin,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.Capacity,
            participantCount,
            entity.CreatedAtUtc,
            entity.IsCancelled,
            entity.RecapSummary,
            entity.RecapDistanceKilometers,
            entity.RecapDurationMinutes,
            entity.RecapCreatedAtUtc,
            entity.RecapCreatedByUserId,
            entity.RecapUpdatedAtUtc);
    }

    private static EventJoinRequestResponse ToJoinRequestResponse(EventParticipantEntity entity)
    {
        return new EventJoinRequestResponse(
            entity.EventId,
            entity.UserId,
            Enum.Parse<EventParticipantStatus>(entity.Status),
            entity.RequestedAtUtc,
            entity.JoinedAtUtc,
            entity.RespondedAtUtc,
            entity.RespondedByUserId);
    }
}

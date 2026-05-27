using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

public interface IEventRepository
{
    Task<IReadOnlyCollection<Event>> ListAsync(CancellationToken cancellationToken);

    Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Event appEvent, CancellationToken cancellationToken);

    Task<bool> IsParticipantAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<EventJoinResult> JoinAsync(
        Guid eventId,
        Guid userId,
        DateTimeOffset joinedAtUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<EventJoinRequestResponse>> ListJoinRequestsAsync(
        Guid eventId,
        CancellationToken cancellationToken);

    Task<EventJoinDecisionResult> ApproveJoinRequestAsync(
        Guid eventId,
        Guid userId,
        Guid actorUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken);

    Task<EventJoinDecisionResult> RejectJoinRequestAsync(
        Guid eventId,
        Guid userId,
        Guid actorUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken);

    Task<EventJoinDecisionResult> UpsertRecapAsync(
        Guid eventId,
        Guid actorUserId,
        string summary,
        decimal? distanceKilometers,
        int? durationMinutes,
        DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken);
}

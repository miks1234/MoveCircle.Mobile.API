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
}

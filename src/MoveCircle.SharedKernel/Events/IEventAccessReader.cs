namespace MoveCircle.SharedKernel.Events;

public interface IEventAccessReader
{
    Task<bool> CanViewEventScopedContentAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken);
}

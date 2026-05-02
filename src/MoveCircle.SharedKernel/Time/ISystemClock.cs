namespace MoveCircle.SharedKernel.Time;

public interface ISystemClock
{
    DateTimeOffset UtcNow { get; }
}

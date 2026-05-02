namespace MoveCircle.Modules.Events.Application;

public enum EventJoinResult
{
    Success,
    NotFound,
    AlreadyJoined,
    CapacityReached,
    Cancelled
}

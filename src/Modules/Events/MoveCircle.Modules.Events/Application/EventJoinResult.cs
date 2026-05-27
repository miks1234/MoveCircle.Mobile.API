namespace MoveCircle.Modules.Events.Application;

public enum EventJoinResult
{
    Success,
    PendingApproval,
    NotFound,
    AlreadyJoined,
    AlreadyPendingApproval,
    CapacityReached,
    Cancelled
}

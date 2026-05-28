namespace MoveCircle.Modules.Groups.Application;

public enum GroupLeaveResult
{
    Left = 1,
    PendingRequestCancelled = 2,
    NotFound = 3,
    NotMember = 4,
    LastAdmin = 5
}

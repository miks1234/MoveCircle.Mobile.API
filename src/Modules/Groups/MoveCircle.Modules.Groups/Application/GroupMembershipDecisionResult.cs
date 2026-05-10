namespace MoveCircle.Modules.Groups.Application;

public enum GroupMembershipDecisionResult
{
    Success = 1,
    NotFound = 2,
    Forbidden = 3,
    RequestNotFound = 4,
    AlreadyActiveMember = 5
}

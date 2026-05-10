namespace MoveCircle.Modules.Groups.Application;

public enum GroupJoinRequestResult
{
    Joined = 1,
    PendingApproval = 2,
    NotFound = 3,
    AlreadyActiveMember = 4,
    AlreadyPendingApproval = 5,
    InviteOnly = 6
}

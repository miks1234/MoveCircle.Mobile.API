namespace MoveCircle.Modules.Groups.Application;

public enum GroupAdminActionResult
{
    Success = 1,
    NotFound = 2,
    Forbidden = 3,
    MemberNotFound = 4,
    AlreadyAdmin = 5
}

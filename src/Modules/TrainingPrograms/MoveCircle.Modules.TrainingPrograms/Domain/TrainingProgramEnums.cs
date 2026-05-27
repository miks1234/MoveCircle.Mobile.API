namespace MoveCircle.Modules.TrainingPrograms.Domain;

public enum TrainingActivity
{
    Running = 1,
    Cycling = 2,
    Hiking = 3,
    Triathlon = 4,
    Other = 99
}

public enum TrainingProgramVisibility
{
    Public = 1,
    Private = 2,
    Group = 3
}

public enum TrainingProgramMemberStatus
{
    Pending = 1,
    Active = 2,
    Rejected = 3,
    Left = 4
}

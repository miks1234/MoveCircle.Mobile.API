namespace MoveCircle.Modules.Users.Application;

public interface IPasswordComplexityValidator
{
    IReadOnlyCollection<string> Validate(string password, string email);
}

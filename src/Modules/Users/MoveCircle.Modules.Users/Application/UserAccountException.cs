namespace MoveCircle.Modules.Users.Application;

public sealed class UserAccountException : Exception
{
    public UserAccountException(int statusCode, string errorKey, params string[] errors)
        : base(errors.FirstOrDefault() ?? "User account request failed.")
    {
        StatusCode = statusCode;
        ErrorKey = errorKey;
        Errors = errors;
    }

    public int StatusCode { get; }

    public string ErrorKey { get; }

    public IReadOnlyCollection<string> Errors { get; }
}

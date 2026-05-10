namespace MoveCircle.Modules.Users.Application;

public sealed class PasswordComplexityOptions
{
    public int RequiredLength { get; set; } = 12;

    public bool RequireDigit { get; set; } = true;

    public bool RequireLowercase { get; set; } = true;

    public bool RequireUppercase { get; set; } = true;

    public bool RequireNonAlphanumeric { get; set; } = true;
}

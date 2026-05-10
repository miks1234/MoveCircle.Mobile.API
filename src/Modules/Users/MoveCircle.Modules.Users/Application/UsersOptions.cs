namespace MoveCircle.Modules.Users.Application;

public sealed class UsersOptions
{
    public string PublicAppBaseUrl { get; set; } = "http://localhost:5153";

    public int AccountSetupTokenLifetimeMinutes { get; set; } = 1440;

    public int PasswordResetTokenLifetimeMinutes { get; set; } = 60;

    public int EmailConfirmationTokenLifetimeMinutes { get; set; } = 1440;

    public int SessionLifetimeMinutes { get; set; } = 43200;

    public PasswordComplexityOptions Password { get; set; } = new();
}

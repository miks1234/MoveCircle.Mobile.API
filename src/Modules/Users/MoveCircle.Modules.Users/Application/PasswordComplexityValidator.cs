using Microsoft.Extensions.Options;

namespace MoveCircle.Modules.Users.Application;

internal sealed class PasswordComplexityValidator : IPasswordComplexityValidator
{
    private readonly UsersOptions options;

    public PasswordComplexityValidator(IOptions<UsersOptions> options)
    {
        this.options = options.Value;
    }

    public IReadOnlyCollection<string> Validate(string password, string email)
    {
        var errors = new List<string>();
        var rules = options.Password;

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add("Password is required.");
            return errors;
        }

        if (password.Length < rules.RequiredLength)
        {
            errors.Add($"Password must be at least {rules.RequiredLength} characters long.");
        }

        if (password.Any(char.IsWhiteSpace))
        {
            errors.Add("Password cannot contain whitespace.");
        }

        if (rules.RequireDigit && !password.Any(char.IsDigit))
        {
            errors.Add("Password must contain at least one digit.");
        }

        if (rules.RequireLowercase && !password.Any(char.IsLower))
        {
            errors.Add("Password must contain at least one lowercase letter.");
        }

        if (rules.RequireUppercase && !password.Any(char.IsUpper))
        {
            errors.Add("Password must contain at least one uppercase letter.");
        }

        if (rules.RequireNonAlphanumeric && !password.Any(character => !char.IsLetterOrDigit(character)))
        {
            errors.Add("Password must contain at least one symbol.");
        }

        var emailLocalPart = email.Split('@', 2)[0];
        if (emailLocalPart.Length >= 3 &&
            password.Contains(emailLocalPart, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Password cannot contain the email username.");
        }

        return errors;
    }
}

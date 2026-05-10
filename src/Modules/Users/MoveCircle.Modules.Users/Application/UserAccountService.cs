using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Users.Application;

internal sealed class UserAccountService : IUserAccountService
{
    private const string EmailConfirmationPurpose = "EmailConfirmation";
    private const string PasswordResetPurpose = "PasswordReset";
    private const string SetPasswordPurpose = "SetPassword";

    private readonly UsersDbContext dbContext;
    private readonly IUserEmailSender emailSender;
    private readonly IPasswordComplexityValidator passwordValidator;
    private readonly IPasswordHasher<UserAccountEntity> passwordHasher;
    private readonly ISystemClock clock;
    private readonly UsersOptions options;

    public UserAccountService(
        UsersDbContext dbContext,
        IUserEmailSender emailSender,
        IPasswordComplexityValidator passwordValidator,
        IPasswordHasher<UserAccountEntity> passwordHasher,
        ISystemClock clock,
        IOptions<UsersOptions> options)
    {
        this.dbContext = dbContext;
        this.emailSender = emailSender;
        this.passwordValidator = passwordValidator;
        this.passwordHasher = passwordHasher;
        this.clock = clock;
        this.options = options.Value;
    }

    public async Task<SignUpResponse> SignUpAsync(
        SignUpRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        var normalizedEmail = NormalizeForLookup(email);
        var displayName = NormalizeDisplayName(request.DisplayName);

        var exists = await dbContext.Users.AnyAsync(
            user => user.NormalizedEmail == normalizedEmail,
            cancellationToken);

        if (exists)
        {
            throw new UserAccountException(
                StatusCodes.Status409Conflict,
                "email",
                "An account already exists for this email address.");
        }

        var now = clock.UtcNow;
        var user = new UserAccountEntity
        {
            Id = Guid.CreateVersion7(),
            Email = email,
            NormalizedEmail = normalizedEmail,
            DisplayName = displayName,
            CreatedAtUtc = now
        };

        var issuedToken = IssueToken(user.Id, SetPasswordPurpose, now, options.AccountSetupTokenLifetimeMinutes);
        dbContext.Users.Add(user);
        dbContext.UserTokens.Add(issuedToken.Entity);

        await dbContext.SaveChangesAsync(cancellationToken);
        await emailSender.SendSetPasswordEmailAsync(email, issuedToken.Url, cancellationToken);

        return new SignUpResponse(
            user.Id,
            user.Email,
            user.DisplayName,
            EmailConfirmed: false,
            issuedToken.RawToken,
            issuedToken.Url,
            issuedToken.Entity.ExpiresAtUtc);
    }

    public async Task<UserProfileResponse> SetPasswordAsync(
        SetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        ValidatePasswordConfirmation(request.Password, request.ConfirmPassword, email);

        var now = clock.UtcNow;
        var token = await GetValidTokenAsync(email, SetPasswordPurpose, request.Token, now, cancellationToken);
        var user = token.User;

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        user.EmailConfirmedAtUtc ??= now;
        user.UpdatedAtUtc = now;
        token.ConsumedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToProfile(user);
    }

    public async Task<SignInResponse> SignInAsync(
        SignInRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        var user = await GetUserByEmailAsync(email, cancellationToken);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new UserAccountException(
                StatusCodes.Status401Unauthorized,
                "credentials",
                "Email or password is incorrect.");
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification is PasswordVerificationResult.Failed)
        {
            throw new UserAccountException(
                StatusCodes.Status401Unauthorized,
                "credentials",
                "Email or password is incorrect.");
        }

        if (user.EmailConfirmedAtUtc is null)
        {
            throw new UserAccountException(
                StatusCodes.Status403Forbidden,
                "email",
                "Email address must be confirmed before signing in.");
        }

        var now = clock.UtcNow;
        var rawSessionToken = GenerateToken();
        var session = new UserSessionEntity
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            TokenHash = SessionTokenHasher.Hash(rawSessionToken),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(options.SessionLifetimeMinutes)
        };

        user.LastSignedInAtUtc = now;
        user.UpdatedAtUtc = now;
        dbContext.UserSessions.Add(session);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new SignInResponse(
            user.Id,
            user.Email,
            user.DisplayName,
            EmailConfirmed: true,
            rawSessionToken,
            session.ExpiresAtUtc);
    }

    public async Task<TokenResponse> RequestPasswordResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        var user = await GetUserByEmailAsync(email, cancellationToken);

        if (user is null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return new TokenResponse(
                email,
                Token: null,
                Url: null,
                ExpiresAtUtc: null,
                "If the account exists, a password reset email will be sent.");
        }

        var issuedToken = IssueToken(user.Id, PasswordResetPurpose, clock.UtcNow, options.PasswordResetTokenLifetimeMinutes);
        dbContext.UserTokens.Add(issuedToken.Entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await emailSender.SendPasswordResetEmailAsync(email, issuedToken.Url, cancellationToken);

        return new TokenResponse(
            email,
            issuedToken.RawToken,
            issuedToken.Url,
            issuedToken.Entity.ExpiresAtUtc,
            "Password reset token created for local testing.");
    }

    public async Task<UserProfileResponse> ConfirmPasswordResetAsync(
        ConfirmPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        ValidatePasswordConfirmation(request.Password, request.ConfirmPassword, email);

        var now = clock.UtcNow;
        var token = await GetValidTokenAsync(email, PasswordResetPurpose, request.Token, now, cancellationToken);
        var user = token.User;

        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        user.UpdatedAtUtc = now;
        token.ConsumedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToProfile(user);
    }

    public async Task<TokenResponse> RequestEmailConfirmationAsync(
        RequestEmailConfirmationRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        var user = await GetUserByEmailAsync(email, cancellationToken);

        if (user is null || user.EmailConfirmedAtUtc is not null)
        {
            return new TokenResponse(
                email,
                Token: null,
                Url: null,
                ExpiresAtUtc: null,
                "If confirmation is required, an email confirmation link will be sent.");
        }

        var issuedToken = IssueToken(user.Id, EmailConfirmationPurpose, clock.UtcNow, options.EmailConfirmationTokenLifetimeMinutes);
        dbContext.UserTokens.Add(issuedToken.Entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await emailSender.SendEmailConfirmationAsync(email, issuedToken.Url, cancellationToken);

        return new TokenResponse(
            email,
            issuedToken.RawToken,
            issuedToken.Url,
            issuedToken.Entity.ExpiresAtUtc,
            "Email confirmation token created for local testing.");
    }

    public async Task<UserProfileResponse> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmailAddress(request.Email);
        var now = clock.UtcNow;
        var token = await GetValidTokenAsync(email, EmailConfirmationPurpose, request.Token, now, cancellationToken);
        var user = token.User;

        user.EmailConfirmedAtUtc ??= now;
        user.UpdatedAtUtc = now;
        token.ConsumedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ToProfile(user);
    }

    private async Task<UserAccountEntity?> GetUserByEmailAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeForLookup(email);
        return await dbContext.Users.SingleOrDefaultAsync(
            user => user.NormalizedEmail == normalizedEmail,
            cancellationToken);
    }

    private async Task<UserTokenEntity> GetValidTokenAsync(
        string email,
        string purpose,
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = NormalizeForLookup(email);
        var tokenHash = SessionTokenHasher.Hash(rawToken);

        var token = await dbContext.UserTokens
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.User.NormalizedEmail == normalizedEmail &&
                    candidate.Purpose == purpose &&
                    candidate.TokenHash == tokenHash &&
                    candidate.ConsumedAtUtc == null &&
                    candidate.ExpiresAtUtc > now,
                cancellationToken);

        if (token is null)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                "token",
                "Token is invalid or expired.");
        }

        return token;
    }

    private IssuedToken IssueToken(
        Guid userId,
        string purpose,
        DateTimeOffset now,
        int lifetimeMinutes)
    {
        var rawToken = GenerateToken();
        var url = BuildUrl(purpose, rawToken);

        return new IssuedToken(
            rawToken,
            url,
            new UserTokenEntity
            {
                Id = Guid.CreateVersion7(),
                UserId = userId,
                Purpose = purpose,
                TokenHash = SessionTokenHasher.Hash(rawToken),
                CreatedAtUtc = now,
                ExpiresAtUtc = now.AddMinutes(lifetimeMinutes)
            });
    }

    private void ValidatePasswordConfirmation(string password, string confirmPassword, string email)
    {
        var errors = passwordValidator.Validate(password, email).ToList();

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            errors.Add("Password and confirmation password must match.");
        }

        if (errors.Count > 0)
        {
            throw new UserAccountException(StatusCodes.Status400BadRequest, "password", errors.ToArray());
        }
    }

    private string BuildUrl(string purpose, string token)
    {
        var path = purpose switch
        {
            SetPasswordPurpose => "set-password",
            PasswordResetPurpose => "reset-password",
            EmailConfirmationPurpose => "confirm-email",
            _ => "account"
        };

        return $"{options.PublicAppBaseUrl.TrimEnd('/')}/{path}?token={Uri.EscapeDataString(token)}";
    }

    private static string NormalizeEmailAddress(string email)
    {
        email = email.Trim();

        try
        {
            var address = new MailAddress(email);
            return address.Address;
        }
        catch (FormatException)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                "email",
                "Email address is invalid.");
        }
    }

    private static string NormalizeForLookup(string email)
    {
        return email.Trim().ToUpperInvariant();
    }

    private static string? NormalizeDisplayName(string? displayName)
    {
        displayName = displayName?.Trim();

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return null;
        }

        if (displayName.Length > 80)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                "displayName",
                "Display name cannot exceed 80 characters.");
        }

        return displayName;
    }

    private static string GenerateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }

    private static UserProfileResponse ToProfile(UserAccountEntity user)
    {
        return new UserProfileResponse(
            user.Id,
            user.Email,
            user.DisplayName,
            user.EmailConfirmedAtUtc is not null);
    }

    private sealed record IssuedToken(
        string RawToken,
        string Url,
        UserTokenEntity Entity);
}

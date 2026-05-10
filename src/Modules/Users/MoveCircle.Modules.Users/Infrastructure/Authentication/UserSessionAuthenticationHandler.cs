using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MoveCircle.Modules.Users.Application;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using AppClock = MoveCircle.SharedKernel.Time.ISystemClock;

namespace MoveCircle.Modules.Users.Infrastructure.Authentication;

internal sealed class UserSessionAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UsersDbContext dbContext;
    private readonly AppClock clock;

    public UserSessionAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UsersDbContext dbContext,
        AppClock clock)
        : base(options, logger, encoder)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authorization = Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(authorization))
        {
            return AuthenticateResult.NoResult();
        }

        const string bearerPrefix = "Bearer ";
        if (!authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Unsupported authorization scheme.");
        }

        var rawToken = authorization[bearerPrefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return AuthenticateResult.Fail("Bearer token is required.");
        }

        var tokenHash = SessionTokenHasher.Hash(rawToken);
        var now = clock.UtcNow;

        var session = await dbContext.UserSessions
            .AsNoTracking()
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.TokenHash == tokenHash &&
                    candidate.RevokedAtUtc == null &&
                    candidate.ExpiresAtUtc > now &&
                    candidate.User.EmailConfirmedAtUtc != null,
                Context.RequestAborted);

        if (session is null)
        {
            return AuthenticateResult.Fail("Bearer token is invalid or expired.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new(ClaimTypes.Email, session.User.Email),
            new(ClaimTypes.Name, session.User.DisplayName ?? session.User.Email),
            new("session_id", session.Id.ToString())
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer";
        return base.HandleChallengeAsync(properties);
    }
}

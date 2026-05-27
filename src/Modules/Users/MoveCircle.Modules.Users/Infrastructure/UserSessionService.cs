using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Users.Application;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Users.Infrastructure;

internal sealed class UserSessionService : IUserSessionService
{
    private readonly UsersDbContext dbContext;
    private readonly ISystemClock clock;

    public UserSessionService(UsersDbContext dbContext, ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<IReadOnlyCollection<UserSessionResponse>> ListAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken)
    {
        var sessions = await dbContext.UserSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId)
            .OrderByDescending(session => session.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return sessions
            .Select(session => new UserSessionResponse(
                session.Id,
                session.UserId,
                session.CreatedAtUtc,
                session.ExpiresAtUtc,
                session.RevokedAtUtc,
                currentSessionId == session.Id))
            .ToArray();
    }

    public async Task<bool> RevokeAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.UserSessions.SingleOrDefaultAsync(
            candidate => candidate.UserId == userId && candidate.Id == sessionId,
            cancellationToken);

        if (session is null)
        {
            return false;
        }

        session.RevokedAtUtc ??= clock.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> RevokeOthersAsync(
        Guid userId,
        Guid currentSessionId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var sessions = await dbContext.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.Id != currentSessionId &&
                session.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.RevokedAtUtc = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return sessions.Count;
    }
}

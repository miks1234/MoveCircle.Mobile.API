using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Events.Domain;
using MoveCircle.Modules.Events.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Events;

namespace MoveCircle.Modules.Events.Infrastructure;

internal sealed class EventAccessReader : IEventAccessReader
{
    private readonly EventsDbContext dbContext;

    public EventAccessReader(EventsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<bool> CanViewEventScopedContentAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var active = EventParticipantStatus.Active.ToString();

        return dbContext.Events.AnyAsync(
            candidate =>
                candidate.Id == eventId &&
                !candidate.IsCancelled &&
                (candidate.OrganizerId == userId ||
                 candidate.Participants.Any(participant =>
                     participant.UserId == userId &&
                     participant.Status == active)),
            cancellationToken);
    }
}

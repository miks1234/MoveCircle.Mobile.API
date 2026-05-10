using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Infrastructure.Persistence;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Events.Infrastructure;

internal sealed class EventMediaService : IEventMediaService
{
    private readonly EventsDbContext dbContext;
    private readonly IMediaStorage mediaStorage;
    private readonly ISystemClock clock;

    public EventMediaService(
        EventsDbContext dbContext,
        IMediaStorage mediaStorage,
        ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.mediaStorage = mediaStorage;
        this.clock = clock;
    }

    public async Task<EventMediaResponse?> UploadAsync(
        Guid eventId,
        Guid userId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken)
    {
        MediaContentPolicy.ValidateLength(length, MediaContentPolicy.MaxEventMediaBytes, "Event media");
        var extension = MediaContentPolicy.GetEventMediaExtension(contentType);

        var exists = await dbContext.Events.AnyAsync(
            candidate => candidate.Id == eventId && !candidate.IsCancelled,
            cancellationToken);

        if (!exists)
        {
            return null;
        }

        var mediaId = Guid.CreateVersion7();
        var blobName = MediaBlobName.EventMedia(eventId, mediaId, extension);
        var entity = new EventMediaEntity
        {
            Id = mediaId,
            EventId = eventId,
            BlobName = blobName,
            MediaType = MediaContentPolicy.GetEventMediaType(contentType),
            FileName = NormalizeFileName(fileName, extension),
            ContentType = contentType,
            Length = length,
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow
        };

        await mediaStorage.StoreAsync(blobName, content, contentType, cancellationToken);

        dbContext.EventMedia.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(entity);
    }

    public async Task<IReadOnlyCollection<EventMediaResponse>> ListAsync(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var media = await dbContext.EventMedia
            .AsNoTracking()
            .Where(candidate => candidate.EventId == eventId)
            .OrderByDescending(candidate => candidate.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return media.Select(ToResponse).ToArray();
    }

    public async Task<EventMediaFile?> GetAsync(
        Guid eventId,
        Guid mediaId,
        CancellationToken cancellationToken)
    {
        var media = await dbContext.EventMedia
            .AsNoTracking()
            .SingleOrDefaultAsync(
                candidate => candidate.EventId == eventId && candidate.Id == mediaId,
                cancellationToken);

        if (media is null)
        {
            return null;
        }

        var content = await mediaStorage.OpenReadAsync(media.BlobName, cancellationToken);
        return content is null
            ? null
            : new EventMediaFile(content, media.FileName, media.ContentType);
    }

    private static EventMediaResponse ToResponse(EventMediaEntity entity)
    {
        return new EventMediaResponse(
            entity.Id,
            entity.EventId,
            entity.MediaType,
            entity.FileName,
            entity.ContentType,
            entity.Length,
            entity.CreatedByUserId,
            entity.CreatedAtUtc,
            $"/api/v1/events/{entity.EventId}/media/{entity.Id}");
    }

    private static string NormalizeFileName(string fileName, string extension)
    {
        fileName = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(fileName) ? $"event-media{extension}" : fileName;
    }
}

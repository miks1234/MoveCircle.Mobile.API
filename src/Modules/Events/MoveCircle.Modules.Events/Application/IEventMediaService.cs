namespace MoveCircle.Modules.Events.Application;

public interface IEventMediaService
{
    Task<EventMediaResponse?> UploadAsync(
        Guid eventId,
        Guid userId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<EventMediaResponse>> ListAsync(
        Guid eventId,
        CancellationToken cancellationToken);

    Task<EventMediaFile?> GetAsync(
        Guid eventId,
        Guid mediaId,
        CancellationToken cancellationToken);
}

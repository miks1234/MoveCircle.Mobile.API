namespace MoveCircle.SharedKernel.Media;

public interface IMediaStorage
{
    Task StoreAsync(
        string blobName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(
        string blobName,
        CancellationToken cancellationToken);

    Task DeleteIfExistsAsync(
        string blobName,
        CancellationToken cancellationToken);
}

namespace MoveCircle.Modules.Groups.Application;

public interface IGroupProfileImageService
{
    Task<GroupProfileImageDetails?> UploadAsync(
        Guid groupId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken);

    Task<GroupProfileImageFile?> GetAsync(
        Guid groupId,
        CancellationToken cancellationToken);
}

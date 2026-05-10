namespace MoveCircle.Modules.Users.Application;

public interface IUserProfileImageService
{
    Task<ProfileImageDetails?> UploadAsync(
        Guid userId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken);

    Task<ProfileImageFile?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken);
}

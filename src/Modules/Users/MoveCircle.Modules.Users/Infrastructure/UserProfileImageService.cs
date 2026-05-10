using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Users.Application;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Users.Infrastructure;

internal sealed class UserProfileImageService : IUserProfileImageService
{
    private readonly UsersDbContext dbContext;
    private readonly IMediaStorage mediaStorage;
    private readonly ISystemClock clock;

    public UserProfileImageService(
        UsersDbContext dbContext,
        IMediaStorage mediaStorage,
        ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.mediaStorage = mediaStorage;
        this.clock = clock;
    }

    public async Task<ProfileImageDetails?> UploadAsync(
        Guid userId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken)
    {
        MediaContentPolicy.ValidateLength(length, MediaContentPolicy.MaxProfileImageBytes, "Profile image");
        var extension = MediaContentPolicy.GetProfileImageExtension(contentType);

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId,
            cancellationToken);

        if (user is null)
        {
            return null;
        }

        var previousBlobName = user.ProfileImageBlobName;
        var blobName = MediaBlobName.UserProfileImage(userId, extension);

        await mediaStorage.StoreAsync(blobName, content, contentType, cancellationToken);

        user.ProfileImageBlobName = blobName;
        user.ProfileImageFileName = NormalizeFileName(fileName, extension);
        user.ProfileImageContentType = contentType;
        user.ProfileImageLength = length;
        user.ProfileImageUpdatedAtUtc = clock.UtcNow;
        user.UpdatedAtUtc = clock.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(previousBlobName))
        {
            await mediaStorage.DeleteIfExistsAsync(previousBlobName, cancellationToken);
        }

        return new ProfileImageDetails(
            user.Id,
            user.ProfileImageFileName,
            user.ProfileImageContentType,
            user.ProfileImageLength.Value,
            user.ProfileImageUpdatedAtUtc.Value);
    }

    public async Task<ProfileImageFile?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        if (user?.ProfileImageBlobName is null ||
            user.ProfileImageFileName is null ||
            user.ProfileImageContentType is null)
        {
            return null;
        }

        var content = await mediaStorage.OpenReadAsync(user.ProfileImageBlobName, cancellationToken);
        return content is null
            ? null
            : new ProfileImageFile(content, user.ProfileImageFileName, user.ProfileImageContentType);
    }

    private static string NormalizeFileName(string fileName, string extension)
    {
        fileName = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(fileName) ? $"profile{extension}" : fileName;
    }
}

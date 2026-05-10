using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Groups.Application;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Media;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Groups.Infrastructure;

internal sealed class GroupProfileImageService : IGroupProfileImageService
{
    private readonly GroupsDbContext dbContext;
    private readonly IMediaStorage mediaStorage;
    private readonly ISystemClock clock;

    public GroupProfileImageService(
        GroupsDbContext dbContext,
        IMediaStorage mediaStorage,
        ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.mediaStorage = mediaStorage;
        this.clock = clock;
    }

    public async Task<GroupProfileImageDetails?> UploadAsync(
        Guid groupId,
        string fileName,
        string contentType,
        long length,
        Stream content,
        CancellationToken cancellationToken)
    {
        MediaContentPolicy.ValidateLength(length, MediaContentPolicy.MaxProfileImageBytes, "Group profile image");
        var extension = MediaContentPolicy.GetProfileImageExtension(contentType);

        var group = await dbContext.Groups.SingleOrDefaultAsync(
            candidate => candidate.Id == groupId,
            cancellationToken);

        if (group is null)
        {
            return null;
        }

        var previousBlobName = group.ProfileImageBlobName;
        var blobName = MediaBlobName.GroupProfileImage(groupId, extension);
        var now = clock.UtcNow;

        await mediaStorage.StoreAsync(blobName, content, contentType, cancellationToken);

        group.ProfileImageBlobName = blobName;
        group.ProfileImageFileName = NormalizeFileName(fileName, extension);
        group.ProfileImageContentType = contentType;
        group.ProfileImageLength = length;
        group.ProfileImageUpdatedAtUtc = now;
        group.UpdatedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(previousBlobName))
        {
            await mediaStorage.DeleteIfExistsAsync(previousBlobName, cancellationToken);
        }

        return new GroupProfileImageDetails(
            group.Id,
            group.ProfileImageFileName,
            group.ProfileImageContentType,
            group.ProfileImageLength.Value,
            group.ProfileImageUpdatedAtUtc.Value);
    }

    public async Task<GroupProfileImageFile?> GetAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        var group = await dbContext.Groups
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken);

        if (group?.ProfileImageBlobName is null ||
            group.ProfileImageFileName is null ||
            group.ProfileImageContentType is null)
        {
            return null;
        }

        var content = await mediaStorage.OpenReadAsync(group.ProfileImageBlobName, cancellationToken);
        return content is null
            ? null
            : new GroupProfileImageFile(content, group.ProfileImageFileName, group.ProfileImageContentType);
    }

    private static string NormalizeFileName(string fileName, string extension)
    {
        fileName = Path.GetFileName(fileName);
        return string.IsNullOrWhiteSpace(fileName) ? $"group-profile{extension}" : fileName;
    }
}

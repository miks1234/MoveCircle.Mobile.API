namespace MoveCircle.SharedKernel.Media;

public static class MediaBlobName
{
    public static string UserProfileImage(Guid userId, string extension)
    {
        return $"users/{userId:N}/profile/{Guid.CreateVersion7():N}{extension}";
    }

    public static string GroupProfileImage(Guid groupId, string extension)
    {
        return $"groups/{groupId:N}/profile/{Guid.CreateVersion7():N}{extension}";
    }

    public static string EventMedia(Guid eventId, Guid mediaId, string extension)
    {
        return $"events/{eventId:N}/media/{mediaId:N}{extension}";
    }

    public static string PostMedia(Guid postId, Guid mediaId, string extension)
    {
        return $"posts/{postId:N}/media/{mediaId:N}{extension}";
    }
}

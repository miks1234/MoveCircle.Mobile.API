namespace MoveCircle.SharedKernel.Media;

public static class MediaContentPolicy
{
    public const long MaxProfileImageBytes = 5 * 1024 * 1024;
    public const long MaxEventMediaBytes = 200 * 1024 * 1024;
    public const long MaxPostMediaBytes = 200 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> SupportedProfileImageContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp",
            ["image/gif"] = ".gif"
        };

    private static readonly IReadOnlyDictionary<string, string> SupportedEventContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp",
            ["image/gif"] = ".gif",
            ["video/mp4"] = ".mp4",
            ["video/quicktime"] = ".mov",
            ["video/webm"] = ".webm"
        };

    public static string GetProfileImageExtension(string contentType)
    {
        if (SupportedProfileImageContentTypes.TryGetValue(contentType, out var extension))
        {
            return extension;
        }

        throw new MediaValidationException(
            "file",
            ["Profile image must be a JPEG, PNG, WebP, or GIF file."]);
    }

    public static string GetEventMediaExtension(string contentType)
    {
        if (SupportedEventContentTypes.TryGetValue(contentType, out var extension))
        {
            return extension;
        }

        throw new MediaValidationException(
            "file",
            ["Event media must be an image (JPEG, PNG, WebP, GIF) or video (MP4, MOV, WebM)."]);
    }

    public static string GetPostMediaExtension(string contentType)
    {
        if (SupportedEventContentTypes.TryGetValue(contentType, out var extension))
        {
            return extension;
        }

        throw new MediaValidationException(
            "file",
            ["Post media must be an image (JPEG, PNG, WebP, GIF) or video (MP4, MOV, WebM)."]);
    }

    public static string GetEventMediaType(string contentType)
    {
        _ = GetEventMediaExtension(contentType);
        return contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "Video" : "Image";
    }

    public static string GetPostMediaType(string contentType)
    {
        _ = GetPostMediaExtension(contentType);
        return contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ? "Video" : "Image";
    }

    public static void ValidateLength(long length, long maxBytes, string label)
    {
        if (length <= 0)
        {
            throw new MediaValidationException("file", [$"{label} file is required."]);
        }

        if (length > maxBytes)
        {
            throw new MediaValidationException(
                "file",
                [$"{label} cannot exceed {maxBytes / 1024 / 1024} MB."]);
        }
    }
}

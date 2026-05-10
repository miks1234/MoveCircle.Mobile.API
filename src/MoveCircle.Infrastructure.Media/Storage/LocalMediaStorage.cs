using Microsoft.Extensions.Options;
using MoveCircle.SharedKernel.Media;

namespace MoveCircle.Infrastructure.Media.Storage;

internal sealed class LocalMediaStorage : IMediaStorage
{
    private readonly string rootPath;

    public LocalMediaStorage(IOptions<MediaStorageOptions> options)
    {
        rootPath = Path.GetFullPath(options.Value.LocalRootPath);
        Directory.CreateDirectory(rootPath);
    }

    public async Task StoreAsync(
        string blobName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var path = GetPath(blobName);
        var directory = Path.GetDirectoryName(path);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        await using var file = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 64 * 1024,
            useAsync: true);

        await content.CopyToAsync(file, cancellationToken);
    }

    public Task<Stream?> OpenReadAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var path = GetPath(blobName);
        if (!File.Exists(path))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 64 * 1024,
            useAsync: true);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteIfExistsAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var path = GetPath(blobName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        return Task.CompletedTask;
    }

    private string GetPath(string blobName)
    {
        var segments = blobName.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 ||
            segments.Any(segment => segment is "." or ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            throw new InvalidOperationException("Blob name is invalid.");
        }

        var path = Path.GetFullPath(Path.Combine([rootPath, .. segments]));
        if (!path.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Blob path resolves outside the media root.");
        }

        return path;
    }
}

using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using MoveCircle.SharedKernel.Media;

namespace MoveCircle.Infrastructure.Media.Storage;

internal sealed class AzureBlobMediaStorage : IMediaStorage
{
    private readonly BlobContainerClient containerClient;

    public AzureBlobMediaStorage(IOptions<MediaStorageOptions> options)
    {
        var azure = options.Value.Azure;
        ArgumentException.ThrowIfNullOrWhiteSpace(azure.ConnectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(azure.ContainerName);

        containerClient = new BlobContainerClient(azure.ConnectionString, azure.ContainerName);
    }

    public async Task StoreAsync(
        string blobName,
        Stream content,
        string contentType,
        CancellationToken cancellationToken)
    {
        await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var blobClient = containerClient.GetBlobClient(blobName);
        await blobClient.UploadAsync(
            content,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType
                }
            },
            cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var blobClient = containerClient.GetBlobClient(blobName);

        if (!await blobClient.ExistsAsync(cancellationToken))
        {
            return null;
        }

        return await blobClient.OpenReadAsync(
            new BlobOpenReadOptions(allowModifications: false),
            cancellationToken);
    }

    public async Task DeleteIfExistsAsync(
        string blobName,
        CancellationToken cancellationToken)
    {
        var blobClient = containerClient.GetBlobClient(blobName);
        await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }
}

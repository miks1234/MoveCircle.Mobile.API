namespace MoveCircle.Infrastructure.Media.Storage;

public sealed class MediaStorageOptions
{
    public string Provider { get; set; } = "Local";

    public string LocalRootPath { get; set; } = "App_Data/Media";

    public AzureBlobStorageOptions Azure { get; set; } = new();
}

public sealed class AzureBlobStorageOptions
{
    public string? ConnectionString { get; set; }

    public string ContainerName { get; set; } = "movecircle-media";
}

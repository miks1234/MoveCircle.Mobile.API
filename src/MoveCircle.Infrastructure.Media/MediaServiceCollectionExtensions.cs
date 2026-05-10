using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MoveCircle.Infrastructure.Media.Storage;
using MoveCircle.SharedKernel.Media;

namespace MoveCircle.Infrastructure.Media;

public static class MediaServiceCollectionExtensions
{
    public static IServiceCollection AddMediaInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MediaStorageOptions>(configuration.GetSection("Media"));
        services.AddSingleton<IMediaStorage>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<MediaStorageOptions>>().Value;

            return string.Equals(options.Provider, "AzureBlob", StringComparison.OrdinalIgnoreCase)
                ? ActivatorUtilities.CreateInstance<AzureBlobMediaStorage>(serviceProvider)
                : ActivatorUtilities.CreateInstance<LocalMediaStorage>(serviceProvider);
        });

        return services;
    }
}

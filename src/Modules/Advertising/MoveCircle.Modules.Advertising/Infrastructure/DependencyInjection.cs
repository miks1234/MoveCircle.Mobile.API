using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Advertising.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAdvertisingModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IModuleDatabaseMigrator, AdvertisingModuleDatabaseMigrator>();
        services.AddDbContext<AdvertisingDbContext>(options => options.UseSqlServer(connectionString));

        return services;
    }
}

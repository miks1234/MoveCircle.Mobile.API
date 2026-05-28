using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Messaging.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IModuleDatabaseMigrator, MessagingModuleDatabaseMigrator>();
        services.AddDbContext<MessagingDbContext>(options => options.UseSqlServer(connectionString));

        return services;
    }
}

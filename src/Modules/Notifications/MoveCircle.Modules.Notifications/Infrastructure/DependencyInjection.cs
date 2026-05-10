using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Notifications.Application;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<INotificationRepository, EfNotificationRepository>();
        services.AddScoped<IModuleDatabaseMigrator, NotificationsModuleDatabaseMigrator>();
        services.AddDbContext<NotificationsDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}

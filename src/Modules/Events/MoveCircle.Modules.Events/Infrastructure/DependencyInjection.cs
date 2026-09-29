using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Events;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Events.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddEventsModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IEventRepository, EfEventRepository>();
        services.AddScoped<IEventMediaService, EventMediaService>();
        services.AddScoped<IEventAccessReader, EventAccessReader>();
        services.AddScoped<IModuleDatabaseMigrator, EventsModuleDatabaseMigrator>();
        services.AddDbContext<EventsDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Safety.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Safety.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSafetyModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IModuleDatabaseMigrator, SafetyModuleDatabaseMigrator>();
        services.AddDbContext<SafetyDbContext>(options => options.UseSqlServer(connectionString));

        return services;
    }
}

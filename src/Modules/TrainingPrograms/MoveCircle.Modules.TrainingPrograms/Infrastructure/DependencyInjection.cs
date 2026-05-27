using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.TrainingPrograms.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTrainingProgramsModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IModuleDatabaseMigrator, TrainingProgramsModuleDatabaseMigrator>();
        services.AddDbContext<TrainingProgramsDbContext>(options => options.UseSqlServer(connectionString));

        return services;
    }
}

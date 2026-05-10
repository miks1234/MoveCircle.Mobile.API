using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Groups.Application;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Groups;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Groups.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddGroupsModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IGroupRepository, EfGroupRepository>();
        services.AddScoped<IGroupMembershipReader, GroupMembershipReader>();
        services.AddScoped<IGroupProfileImageService, GroupProfileImageService>();
        services.AddScoped<IModuleDatabaseMigrator, GroupsModuleDatabaseMigrator>();
        services.AddDbContext<GroupsDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}

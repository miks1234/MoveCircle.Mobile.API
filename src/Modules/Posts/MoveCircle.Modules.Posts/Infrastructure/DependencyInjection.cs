using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Posts.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPostsModule(
        this IServiceCollection services,
        string? connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<IPostRepository, EfPostRepository>();
        services.AddScoped<IModuleDatabaseMigrator, PostsModuleDatabaseMigrator>();
        services.AddDbContext<PostsDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}

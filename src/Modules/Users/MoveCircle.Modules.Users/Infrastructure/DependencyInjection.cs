using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Users.Application;
using MoveCircle.Modules.Users.Infrastructure.Authentication;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Users;
using AppClock = MoveCircle.SharedKernel.Time.ISystemClock;
using AppSystemClock = MoveCircle.SharedKernel.Time.SystemClock;

namespace MoveCircle.Modules.Users.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddUsersModule(
        this IServiceCollection services,
        string? connectionString,
        IConfiguration configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.Configure<UsersOptions>(configuration.GetSection("Users"));
        services.AddSingleton<AppClock, AppSystemClock>();
        services.AddScoped<IPasswordHasher<UserAccountEntity>, PasswordHasher<UserAccountEntity>>();
        services.AddScoped<IPasswordComplexityValidator, PasswordComplexityValidator>();
        services.AddScoped<IUserEmailSender, NoOpUserEmailSender>();
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.AddScoped<IUserProfileDetailsService, UserProfileDetailsService>();
        services.AddScoped<IUserProfileImageService, UserProfileImageService>();
        services.AddScoped<IUserSessionService, UserSessionService>();
        services.AddScoped<UserFollowService>();
        services.AddScoped<IUserFollowService>(provider => provider.GetRequiredService<UserFollowService>());
        services.AddScoped<IUserFollowReader>(provider => provider.GetRequiredService<UserFollowService>());
        services.AddScoped<IUserDirectoryReader, UserDirectoryReader>();
        services.AddScoped<IModuleDatabaseMigrator, UsersModuleDatabaseMigrator>();
        services.AddAuthentication(UserSessionAuthenticationDefaults.AuthenticationScheme)
            .AddScheme<AuthenticationSchemeOptions, UserSessionAuthenticationHandler>(
                UserSessionAuthenticationDefaults.AuthenticationScheme,
                _ => { });
        services.AddAuthorization();
        services.AddDbContext<UsersDbContext>(options =>
        {
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}

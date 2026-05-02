using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Notifications.Application;
using MoveCircle.Modules.Notifications.Domain;
using MoveCircle.Modules.Notifications.Infrastructure;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Notifications;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddScoped<INotificationRepository, SqlNotificationRepository>();
        services.AddSingleton<ISqlDatabaseInitializer, NotificationsDatabaseInitializer>();

        return services;
    }

    public static IEndpointRouteBuilder MapNotificationsModule(this IEndpointRouteBuilder endpoints)
    {
        var notifications = endpoints.MapGroup("/api/v1/notifications")
            .WithTags("Notifications");

        notifications.MapGet("/", ListNotificationsAsync);
        notifications.MapPost("/", CreateNotificationAsync);
        notifications.MapPost("/{id:guid}/read", MarkNotificationReadAsync);

        return endpoints;
    }

    private static async Task<IResult> ListNotificationsAsync(
        Guid recipientId,
        INotificationRepository repository,
        CancellationToken cancellationToken,
        bool unreadOnly = false)
    {
        if (recipientId == Guid.Empty)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["recipientId"] = ["Recipient id is required."]
            });
        }

        var notifications = await repository.ListAsync(recipientId, unreadOnly, cancellationToken);
        return Results.Ok(notifications.Select(notification => notification.ToResponse()));
    }

    private static async Task<IResult> CreateNotificationAsync(
        CreateNotificationRequest request,
        INotificationRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        try
        {
            var notification = Notification.Create(
                request.RecipientId,
                request.Type,
                request.Title,
                request.Body,
                request.DeepLink,
                clock.UtcNow);

            await repository.AddAsync(notification, cancellationToken);

            return Results.Created($"/api/v1/notifications/{notification.Id}", notification.ToResponse());
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["notification"] = [exception.Message]
            });
        }
    }

    private static async Task<IResult> MarkNotificationReadAsync(
        Guid id,
        INotificationRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        var marked = await repository.MarkReadAsync(id, clock.UtcNow, cancellationToken);
        return marked ? Results.NoContent() : Results.NotFound();
    }
}

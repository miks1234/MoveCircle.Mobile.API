using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using MoveCircle.Modules.Notifications.Application;
using MoveCircle.Modules.Notifications.Domain;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Notifications;

public static class NotificationsModule
{
    public static IEndpointRouteBuilder MapNotificationsModule(this IEndpointRouteBuilder endpoints)
    {
        var notifications = endpoints.MapGroup("/api/v1/notifications")
            .WithTags("Notifications")
            .RequireAuthorization();

        notifications.MapGet("/", ListNotificationsAsync);
        notifications.MapPost("/", CreateNotificationAsync);
        notifications.MapPost("/{id:guid}/read", MarkNotificationReadAsync);
        notifications.MapPost("/push-devices", RegisterPushDeviceAsync);

        return endpoints;
    }

    private static async Task<IResult> ListNotificationsAsync(
        ClaimsPrincipal user,
        INotificationRepository repository,
        CancellationToken cancellationToken,
        bool unreadOnly = false)
    {
        if (!TryGetCurrentUserId(user, out var recipientId))
        {
            return Results.Unauthorized();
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

            await repository.AddAsync(
                notification,
                request.Channels ?? [NotificationChannel.InApp],
                cancellationToken);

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

    private static async Task<IResult> RegisterPushDeviceAsync(
        RegisterPushDeviceRequest request,
        ClaimsPrincipal user,
        INotificationRepository repository,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.DeviceToken) || string.IsNullOrWhiteSpace(request.Platform))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["device"] = ["Device token and platform are required."]
            });
        }

        var registration = await repository.RegisterPushDeviceAsync(
            userId,
            request.DeviceToken.Trim(),
            request.Platform.Trim(),
            clock.UtcNow,
            cancellationToken);

        return Results.Ok(registration);
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

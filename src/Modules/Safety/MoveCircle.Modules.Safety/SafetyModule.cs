using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Safety.Application;
using MoveCircle.Modules.Safety.Infrastructure.Persistence;
using MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Safety;

public static class SafetyModule
{
    private const string Active = "Active";
    private const string Pending = "Pending";
    private const string Rejected = "Rejected";

    public static IEndpointRouteBuilder MapSafetyModule(this IEndpointRouteBuilder endpoints)
    {
        var safety = endpoints.MapGroup("/api/v1/safety")
            .WithTags("Safety")
            .RequireAuthorization();

        safety.MapGet("/buddies", ListBuddiesAsync);
        safety.MapPost("/buddies/{buddyUserId:guid}", RequestBuddyAsync);
        safety.MapPost("/buddies/{buddyUserId:guid}/accept", AcceptBuddyAsync);
        safety.MapPost("/buddies/{buddyUserId:guid}/reject", RejectBuddyAsync);
        safety.MapGet("/location-shares/active", ListActiveLocationSharesAsync);
        safety.MapPost("/location-shares", StartLocationShareAsync);
        safety.MapPost("/location-shares/{id:guid}/updates", AddLocationUpdateAsync);
        safety.MapGet("/location-shares/{id:guid}/updates", ListLocationUpdatesAsync);
        safety.MapPost("/location-shares/{id:guid}/stop", StopLocationShareAsync);

        return endpoints;
    }

    private static async Task<IResult> ListBuddiesAsync(
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var buddies = await dbContext.BuddyConnections
            .AsNoTracking()
            .Where(connection => connection.UserId == userId || connection.BuddyUserId == userId)
            .OrderByDescending(connection => connection.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(buddies.Select(ToBuddyResponse));
    }

    private static async Task<IResult> RequestBuddyAsync(
        Guid buddyUserId,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (buddyUserId == Guid.Empty || buddyUserId == userId)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["buddyUserId"] = ["Buddy user id must be another app user."]
            });
        }

        var connection = await dbContext.BuddyConnections.SingleOrDefaultAsync(
            candidate =>
                (candidate.UserId == userId && candidate.BuddyUserId == buddyUserId) ||
                (candidate.UserId == buddyUserId && candidate.BuddyUserId == userId),
            cancellationToken);

        if (connection is null)
        {
            connection = new BuddyConnectionEntity
            {
                UserId = userId,
                BuddyUserId = buddyUserId,
                Status = Pending,
                RequestedAtUtc = clock.UtcNow
            };
            dbContext.BuddyConnections.Add(connection);
        }
        else if (connection.Status == Active)
        {
            return Results.Conflict(new { Message = "Users are already buddies." });
        }
        else
        {
            connection.UserId = userId;
            connection.BuddyUserId = buddyUserId;
            connection.Status = Pending;
            connection.RequestedAtUtc = clock.UtcNow;
            connection.RespondedAtUtc = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToBuddyResponse(connection));
    }

    private static Task<IResult> AcceptBuddyAsync(
        Guid buddyUserId,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return RespondBuddyAsync(buddyUserId, user, Active, dbContext, clock, cancellationToken);
    }

    private static Task<IResult> RejectBuddyAsync(
        Guid buddyUserId,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return RespondBuddyAsync(buddyUserId, user, Rejected, dbContext, clock, cancellationToken);
    }

    private static async Task<IResult> RespondBuddyAsync(
        Guid buddyUserId,
        ClaimsPrincipal user,
        string status,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var connection = await dbContext.BuddyConnections.SingleOrDefaultAsync(
            candidate => candidate.UserId == buddyUserId && candidate.BuddyUserId == userId,
            cancellationToken);

        if (connection is null)
        {
            return Results.NotFound();
        }

        connection.Status = status;
        connection.RespondedAtUtc = clock.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(ToBuddyResponse(connection));
    }

    private static async Task<IResult> StartLocationShareAsync(
        StartLocationShareRequest request,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        if (request.DurationMinutes is <= 0 or > 1440)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["durationMinutes"] = ["Location sharing duration must be between 1 and 1440 minutes."]
            });
        }

        if (!await AreActiveBuddiesAsync(userId, request.RecipientUserId, dbContext, cancellationToken))
        {
            return Results.Forbid();
        }

        var now = clock.UtcNow;
        var share = new LocationShareEntity
        {
            Id = Guid.CreateVersion7(),
            OwnerUserId = userId,
            RecipientUserId = request.RecipientUserId,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(request.DurationMinutes)
        };

        dbContext.LocationShares.Add(share);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/safety/location-shares/{share.Id}", ToShareResponse(share, now));
    }

    private static async Task<IResult> ListActiveLocationSharesAsync(
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var now = clock.UtcNow;
        var shares = await dbContext.LocationShares
            .AsNoTracking()
            .Where(share =>
                (share.OwnerUserId == userId || share.RecipientUserId == userId) &&
                share.EndedAtUtc == null &&
                share.ExpiresAtUtc > now)
            .OrderByDescending(share => share.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(shares.Select(share => ToShareResponse(share, now)));
    }

    private static async Task<IResult> AddLocationUpdateAsync(
        Guid id,
        AddLocationUpdateRequest request,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var now = clock.UtcNow;
        var share = await dbContext.LocationShares.SingleOrDefaultAsync(
            candidate => candidate.Id == id,
            cancellationToken);

        if (share is null)
        {
            return Results.NotFound();
        }

        if (share.OwnerUserId != userId)
        {
            return Results.Forbid();
        }

        if (share.EndedAtUtc is not null || share.ExpiresAtUtc <= now)
        {
            return Results.Conflict(new { Message = "Location share is no longer active." });
        }

        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["location"] = ["Latitude must be -90..90 and longitude must be -180..180."]
            });
        }

        var update = new LocationUpdateEntity
        {
            Id = Guid.CreateVersion7(),
            ShareId = id,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            AccuracyMeters = request.AccuracyMeters,
            BatteryPercent = request.BatteryPercent,
            CreatedAtUtc = now
        };

        dbContext.LocationUpdates.Add(update);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/safety/location-shares/{id}/updates", ToUpdateResponse(update));
    }

    private static async Task<IResult> ListLocationUpdatesAsync(
        Guid id,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var share = await dbContext.LocationShares
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (share is null)
        {
            return Results.NotFound();
        }

        if (share.OwnerUserId != userId && share.RecipientUserId != userId)
        {
            return Results.Forbid();
        }

        var updates = await dbContext.LocationUpdates
            .AsNoTracking()
            .Where(update => update.ShareId == id)
            .OrderByDescending(update => update.CreatedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

        return Results.Ok(updates.Select(ToUpdateResponse));
    }

    private static async Task<IResult> StopLocationShareAsync(
        Guid id,
        ClaimsPrincipal user,
        SafetyDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var share = await dbContext.LocationShares.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (share is null)
        {
            return Results.NotFound();
        }

        if (share.OwnerUserId != userId && share.RecipientUserId != userId)
        {
            return Results.Forbid();
        }

        share.EndedAtUtc ??= clock.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static Task<bool> AreActiveBuddiesAsync(
        Guid userId,
        Guid buddyUserId,
        SafetyDbContext dbContext,
        CancellationToken cancellationToken)
    {
        return dbContext.BuddyConnections.AnyAsync(
            connection =>
                connection.Status == Active &&
                ((connection.UserId == userId && connection.BuddyUserId == buddyUserId) ||
                 (connection.UserId == buddyUserId && connection.BuddyUserId == userId)),
            cancellationToken);
    }

    private static BuddyConnectionResponse ToBuddyResponse(BuddyConnectionEntity entity)
    {
        return new BuddyConnectionResponse(
            entity.UserId,
            entity.BuddyUserId,
            entity.Status,
            entity.RequestedAtUtc,
            entity.RespondedAtUtc);
    }

    private static LocationShareResponse ToShareResponse(LocationShareEntity entity, DateTimeOffset now)
    {
        return new LocationShareResponse(
            entity.Id,
            entity.OwnerUserId,
            entity.RecipientUserId,
            entity.CreatedAtUtc,
            entity.ExpiresAtUtc,
            entity.EndedAtUtc,
            entity.EndedAtUtc is null && entity.ExpiresAtUtc > now);
    }

    private static LocationUpdateResponse ToUpdateResponse(LocationUpdateEntity entity)
    {
        return new LocationUpdateResponse(
            entity.Id,
            entity.ShareId,
            entity.Latitude,
            entity.Longitude,
            entity.AccuracyMeters,
            entity.BatteryPercent,
            entity.CreatedAtUtc);
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

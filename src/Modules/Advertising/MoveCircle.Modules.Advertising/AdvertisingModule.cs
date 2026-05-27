using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Advertising.Application;
using MoveCircle.Modules.Advertising.Domain;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Advertising;

public static class AdvertisingModule
{
    public static IEndpointRouteBuilder MapAdvertisingModule(this IEndpointRouteBuilder endpoints)
    {
        var advertisements = endpoints.MapGroup("/api/v1/advertisements")
            .WithTags("Advertising")
            .RequireAuthorization();

        advertisements.MapGet("/", ListAdvertisementsAsync);
        advertisements.MapGet("/{id:guid}", GetAdvertisementAsync);
        advertisements.MapPost("/", CreateAdvertisementAsync);
        advertisements.MapPost("/{id:guid}/activate", ActivateAdvertisementAsync);
        advertisements.MapPost("/{id:guid}/pause", PauseAdvertisementAsync);
        advertisements.MapPost("/{id:guid}/archive", ArchiveAdvertisementAsync);

        return endpoints;
    }

    private static async Task<IResult> ListAdvertisementsAsync(
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken,
        string? activity = null,
        AdvertisementKind? kind = null,
        bool activeOnly = true)
    {
        var now = clock.UtcNow;
        var query = dbContext.Advertisements.AsNoTracking();

        if (activeOnly)
        {
            var active = AdvertisementStatus.Active.ToString();
            query = query.Where(advertisement =>
                advertisement.Status == active &&
                advertisement.StartsAtUtc <= now &&
                advertisement.EndsAtUtc >= now);
        }

        if (kind is not null)
        {
            var kindName = kind.Value.ToString();
            query = query.Where(advertisement => advertisement.Kind == kindName);
        }

        if (!string.IsNullOrWhiteSpace(activity))
        {
            query = query.Where(advertisement =>
                advertisement.TargetActivities == null ||
                advertisement.TargetActivities.Contains(activity));
        }

        var advertisements = await query
            .OrderBy(advertisement => advertisement.EndsAtUtc)
            .ToListAsync(cancellationToken);

        return Results.Ok(advertisements.Select(ToResponse));
    }

    private static async Task<IResult> GetAdvertisementAsync(
        Guid id,
        AdvertisingDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var advertisement = await dbContext.Advertisements
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        return advertisement is null ? Results.NotFound() : Results.Ok(ToResponse(advertisement));
    }

    private static async Task<IResult> CreateAdvertisementAsync(
        CreateAdvertisementRequest request,
        ClaimsPrincipal user,
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["advertisement"] = errors.ToArray()
            });
        }

        var advertisement = new AdvertisementEntity
        {
            Id = Guid.CreateVersion7(),
            Kind = request.Kind.ToString(),
            Status = AdvertisementStatus.Draft.ToString(),
            Title = request.Title.Trim(),
            Description = Normalize(request.Description),
            BusinessName = Normalize(request.BusinessName),
            GroupId = request.GroupId,
            EventId = request.EventId,
            OfferDetails = Normalize(request.OfferDetails),
            RedemptionInstructions = Normalize(request.RedemptionInstructions),
            TargetActivities = ToCsv(request.TargetActivities),
            StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc,
            ImageUrl = Normalize(request.ImageUrl),
            ClickThroughUrl = Normalize(request.ClickThroughUrl),
            CreatedByUserId = userId,
            CreatedAtUtc = clock.UtcNow
        };

        dbContext.Advertisements.Add(advertisement);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/v1/advertisements/{advertisement.Id}", ToResponse(advertisement));
    }

    private static Task<IResult> ActivateAdvertisementAsync(
        Guid id,
        ClaimsPrincipal user,
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(id, user, AdvertisementStatus.Active, dbContext, clock, cancellationToken);
    }

    private static Task<IResult> PauseAdvertisementAsync(
        Guid id,
        ClaimsPrincipal user,
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(id, user, AdvertisementStatus.Paused, dbContext, clock, cancellationToken);
    }

    private static Task<IResult> ArchiveAdvertisementAsync(
        Guid id,
        ClaimsPrincipal user,
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        return ChangeStatusAsync(id, user, AdvertisementStatus.Archived, dbContext, clock, cancellationToken);
    }

    private static async Task<IResult> ChangeStatusAsync(
        Guid id,
        ClaimsPrincipal user,
        AdvertisementStatus status,
        AdvertisingDbContext dbContext,
        ISystemClock clock,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(user, out var userId))
        {
            return Results.Unauthorized();
        }

        var advertisement = await dbContext.Advertisements.SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (advertisement is null)
        {
            return Results.NotFound();
        }

        if (advertisement.CreatedByUserId != userId)
        {
            return Results.Forbid();
        }

        advertisement.Status = status.ToString();
        advertisement.UpdatedAtUtc = clock.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(ToResponse(advertisement));
    }

    private static AdvertisementResponse ToResponse(AdvertisementEntity entity)
    {
        return new AdvertisementResponse(
            entity.Id,
            Enum.Parse<AdvertisementKind>(entity.Kind),
            Enum.Parse<AdvertisementStatus>(entity.Status),
            entity.Title,
            entity.Description,
            entity.BusinessName,
            entity.GroupId,
            entity.EventId,
            entity.OfferDetails,
            entity.RedemptionInstructions,
            FromCsv(entity.TargetActivities),
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.ImageUrl,
            entity.ClickThroughUrl,
            entity.CreatedByUserId,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }

    private static List<string> Validate(CreateAdvertisementRequest request)
    {
        var errors = new List<string>();

        if (!Enum.IsDefined(request.Kind))
        {
            errors.Add("Advertisement kind is invalid.");
        }

        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 160)
        {
            errors.Add("Title is required and cannot exceed 160 characters.");
        }

        if (request.StartsAtUtc >= request.EndsAtUtc)
        {
            errors.Add("Start time must be before end time.");
        }

        return errors;
    }

    private static string? Normalize(string? value)
    {
        value = value?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? ToCsv(IReadOnlyCollection<string>? values)
    {
        var normalized = values?
            .Select(value => value.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return normalized is null || normalized.Length == 0 ? null : string.Join(",", normalized);
    }

    private static IReadOnlyCollection<string> FromCsv(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static bool TryGetCurrentUserId(ClaimsPrincipal user, out Guid userId)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out userId);
    }
}

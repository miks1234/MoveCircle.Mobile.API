using MoveCircle.Modules.Advertising.Domain;

namespace MoveCircle.Modules.Advertising.Application;

public sealed record CreateAdvertisementRequest(
    AdvertisementKind Kind,
    string Title,
    string? Description,
    string? BusinessName,
    Guid? GroupId,
    Guid? EventId,
    string? OfferDetails,
    string? RedemptionInstructions,
    IReadOnlyCollection<string>? TargetActivities,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string? ImageUrl,
    string? ClickThroughUrl);

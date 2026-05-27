namespace MoveCircle.Modules.Advertising.Infrastructure.Persistence.Entities;

public sealed class AdvertisementEntity
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? BusinessName { get; set; }
    public Guid? GroupId { get; set; }
    public Guid? EventId { get; set; }
    public string? OfferDetails { get; set; }
    public string? RedemptionInstructions { get; set; }
    public string? TargetActivities { get; set; }
    public DateTimeOffset StartsAtUtc { get; set; }
    public DateTimeOffset EndsAtUtc { get; set; }
    public string? ImageUrl { get; set; }
    public string? ClickThroughUrl { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
}

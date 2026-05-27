namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

public sealed class LocationUpdateEntity
{
    public Guid Id { get; set; }
    public Guid ShareId { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal? AccuracyMeters { get; set; }
    public int? BatteryPercent { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public LocationShareEntity Share { get; set; } = null!;
}

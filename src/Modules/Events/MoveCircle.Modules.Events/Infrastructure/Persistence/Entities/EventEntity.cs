using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Entities
{
    public class EventEntity
    {
        public Guid Id { get; set; }
        public Guid OrganizerId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Visibility { get; set; } = string.Empty;
        public Guid? GroupId { get; set; }
        public string? LocationName { get; set; }
        public string? StartingLocationName { get; set; }
        public decimal? StartingLatitude { get; set; }
        public decimal? StartingLongitude { get; set; }
        public string? StartingLocationAddress { get; set; }
        public string? RouteGeoJson { get; set; }
        public bool ShowLocationBeforeJoin { get; set; }
        public bool ShowRouteBeforeJoin { get; set; }
        public bool ShowMediaBeforeJoin { get; set; }
        public DateTimeOffset StartsAtUtc { get; set; }
        public DateTimeOffset EndsAtUtc { get; set; }
        public int? Capacity { get; set; }
        public DateTimeOffset CreatedAtUtc { get; set; }
        public bool IsCancelled { get; set; }
        public string? RecapSummary { get; set; }
        public decimal? RecapDistanceKilometers { get; set; }
        public int? RecapDurationMinutes { get; set; }
        public DateTimeOffset? RecapCreatedAtUtc { get; set; }
        public Guid? RecapCreatedByUserId { get; set; }
        public DateTimeOffset? RecapUpdatedAtUtc { get; set; }

        public ICollection<EventParticipantEntity> Participants { get; set; } = new List<EventParticipantEntity>();
        public ICollection<EventMediaEntity> Media { get; set; } = new List<EventMediaEntity>();
    }
}

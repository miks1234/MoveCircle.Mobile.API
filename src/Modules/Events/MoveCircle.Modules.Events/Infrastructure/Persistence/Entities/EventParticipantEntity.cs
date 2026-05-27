using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Entities
{
    public class EventParticipantEntity
    {
        public Guid EventId { get; set; }
        public Guid UserId { get; set; }
        public string Status { get; set; } = "Active";
        public DateTimeOffset RequestedAtUtc { get; set; }
        public DateTimeOffset JoinedAtUtc { get; set; }
        public DateTimeOffset? RespondedAtUtc { get; set; }
        public Guid? RespondedByUserId { get; set; }

        public EventEntity Event { get; set; } = null!;
    }
}

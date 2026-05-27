using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Configurations
{
    public class EventParticipantConfiguration : IEntityTypeConfiguration<EventParticipantEntity>
    {
        public void Configure(EntityTypeBuilder<EventParticipantEntity> entity)
        {
            entity.ToTable("EventParticipants");

            entity.HasKey(e => new { e.EventId, e.UserId });

            entity.Property(e => e.Status)
                  .IsRequired()
                  .HasMaxLength(20)
                  .HasDefaultValue("Active");

            entity.HasOne(e => e.Event)
                  .WithMany(e => e.Participants)
                  .HasForeignKey(e => e.EventId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.UserId)
                  .HasDatabaseName("IX_EventParticipants_UserId");
        }
    }
}

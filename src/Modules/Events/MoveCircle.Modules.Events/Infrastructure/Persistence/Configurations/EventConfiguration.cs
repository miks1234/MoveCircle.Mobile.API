using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Configurations
{
    public class EventConfiguration : IEntityTypeConfiguration<EventEntity>
    {
        public void Configure(EntityTypeBuilder<EventEntity> entity)
        {
            entity.ToTable("Events");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Title)
                  .IsRequired()
                  .HasMaxLength(120);

            entity.Property(e => e.Description)
                  .HasMaxLength(2000);

            entity.Property(e => e.Visibility)
                  .IsRequired()
                  .HasMaxLength(20);

            entity.Property(e => e.LocationName)
                  .HasMaxLength(160);

            entity.Property(e => e.StartingLocationName)
                  .HasMaxLength(160);

            entity.Property(e => e.StartingLatitude)
                  .HasPrecision(9, 6);

            entity.Property(e => e.StartingLongitude)
                  .HasPrecision(9, 6);

            entity.Property(e => e.StartingLocationAddress)
                  .HasMaxLength(300);

            entity.Property(e => e.ShowLocationBeforeJoin)
                  .HasDefaultValue(true);

            entity.Property(e => e.ShowRouteBeforeJoin)
                  .HasDefaultValue(true);

            entity.Property(e => e.ShowMediaBeforeJoin)
                  .HasDefaultValue(true);

            entity.Property(e => e.RecapSummary)
                  .HasMaxLength(4000);

            entity.Property(e => e.RecapDistanceKilometers)
                  .HasPrecision(8, 2);

            entity.Property(e => e.IsCancelled)
                  .HasDefaultValue(false);

            entity.HasIndex(e => e.StartsAtUtc)
                  .HasDatabaseName("IX_Events_StartsAtUtc");
        }
    }
}

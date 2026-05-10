using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence
{
    public class EventsDbContext : DbContext
    {
        public EventsDbContext(DbContextOptions<EventsDbContext> options)
            : base(options) { }

        public DbSet<EventEntity> Events => Set<EventEntity>();
        public DbSet<EventParticipantEntity> EventParticipants => Set<EventParticipantEntity>();
        public DbSet<EventMediaEntity> EventMedia => Set<EventMediaEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("events");

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(EventsDbContext).Assembly);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Safety.Infrastructure.Persistence;

public sealed class SafetyDbContext : DbContext
{
    public SafetyDbContext(DbContextOptions<SafetyDbContext> options)
        : base(options)
    {
    }

    public DbSet<BuddyConnectionEntity> BuddyConnections => Set<BuddyConnectionEntity>();
    public DbSet<LocationShareEntity> LocationShares => Set<LocationShareEntity>();
    public DbSet<LocationUpdateEntity> LocationUpdates => Set<LocationUpdateEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("safety");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SafetyDbContext).Assembly);
    }
}

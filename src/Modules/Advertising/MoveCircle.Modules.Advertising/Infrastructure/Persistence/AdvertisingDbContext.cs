using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Advertising.Infrastructure.Persistence;

public sealed class AdvertisingDbContext : DbContext
{
    public AdvertisingDbContext(DbContextOptions<AdvertisingDbContext> options)
        : base(options)
    {
    }

    public DbSet<AdvertisementEntity> Advertisements => Set<AdvertisementEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("advertising");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AdvertisingDbContext).Assembly);
    }
}

using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Groups.Infrastructure.Persistence;

public sealed class GroupsDbContext : DbContext
{
    public GroupsDbContext(DbContextOptions<GroupsDbContext> options)
        : base(options)
    {
    }

    public DbSet<GroupEntity> Groups => Set<GroupEntity>();

    public DbSet<GroupActivityEntity> GroupActivities => Set<GroupActivityEntity>();

    public DbSet<GroupMembershipEntity> GroupMemberships => Set<GroupMembershipEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("groups");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GroupsDbContext).Assembly);
    }
}

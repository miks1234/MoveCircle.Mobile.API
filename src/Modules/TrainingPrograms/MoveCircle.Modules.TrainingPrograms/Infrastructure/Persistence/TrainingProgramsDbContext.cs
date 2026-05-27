using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence;

public sealed class TrainingProgramsDbContext : DbContext
{
    public TrainingProgramsDbContext(DbContextOptions<TrainingProgramsDbContext> options)
        : base(options)
    {
    }

    public DbSet<TrainingProgramEntity> TrainingPrograms => Set<TrainingProgramEntity>();
    public DbSet<TrainingProgramMemberEntity> TrainingProgramMembers => Set<TrainingProgramMemberEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("training");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TrainingProgramsDbContext).Assembly);
    }
}

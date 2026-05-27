using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Configurations;

internal sealed class TrainingProgramConfiguration : IEntityTypeConfiguration<TrainingProgramEntity>
{
    public void Configure(EntityTypeBuilder<TrainingProgramEntity> entity)
    {
        entity.ToTable("TrainingPrograms");
        entity.HasKey(program => program.Id);
        entity.Property(program => program.Title).IsRequired().HasMaxLength(160);
        entity.Property(program => program.Description).HasMaxLength(2000);
        entity.Property(program => program.Activity).IsRequired().HasMaxLength(40);
        entity.Property(program => program.Visibility).IsRequired().HasMaxLength(20);
        entity.Property(program => program.GoalRaceName).HasMaxLength(160);
        entity.Property(program => program.WeeklySchedule).HasMaxLength(4000);
        entity.Property(program => program.IsCancelled).HasDefaultValue(false);
        entity.HasIndex(program => new { program.Activity, program.StartsAtUtc }).HasDatabaseName("IX_TrainingPrograms_Activity_StartsAtUtc");
        entity.HasIndex(program => program.CreatedByUserId).HasDatabaseName("IX_TrainingPrograms_CreatedByUserId");
    }
}

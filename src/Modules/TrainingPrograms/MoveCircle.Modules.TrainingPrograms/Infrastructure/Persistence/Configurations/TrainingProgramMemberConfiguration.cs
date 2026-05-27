using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence.Configurations;

internal sealed class TrainingProgramMemberConfiguration : IEntityTypeConfiguration<TrainingProgramMemberEntity>
{
    public void Configure(EntityTypeBuilder<TrainingProgramMemberEntity> entity)
    {
        entity.ToTable("TrainingProgramMembers");
        entity.HasKey(member => new { member.ProgramId, member.UserId });
        entity.Property(member => member.Status).IsRequired().HasMaxLength(20);
        entity.HasOne(member => member.Program)
            .WithMany(program => program.Members)
            .HasForeignKey(member => member.ProgramId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(member => new { member.UserId, member.Status }).HasDatabaseName("IX_TrainingProgramMembers_UserId_Status");
        entity.HasIndex(member => new { member.ProgramId, member.Status }).HasDatabaseName("IX_TrainingProgramMembers_ProgramId_Status");
    }
}

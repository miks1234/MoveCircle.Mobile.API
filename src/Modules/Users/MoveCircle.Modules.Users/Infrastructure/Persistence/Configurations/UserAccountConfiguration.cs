using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccountEntity>
{
    public void Configure(EntityTypeBuilder<UserAccountEntity> entity)
    {
        entity.ToTable("Users");
        entity.HasKey(user => user.Id);

        entity.Property(user => user.Email)
            .IsRequired()
            .HasMaxLength(320);

        entity.Property(user => user.NormalizedEmail)
            .IsRequired()
            .HasMaxLength(320);

        entity.Property(user => user.DisplayName)
            .HasMaxLength(80);

        entity.Property(user => user.PasswordHash)
            .HasMaxLength(1000);

        entity.Property(user => user.Bio)
            .HasMaxLength(500);

        entity.Property(user => user.BroadLocation)
            .HasMaxLength(120);

        entity.Property(user => user.PreferredActivitiesJson)
            .HasMaxLength(1000);

        entity.Property(user => user.Pace)
            .HasMaxLength(80);

        entity.Property(user => user.SkillLevel)
            .HasMaxLength(80);

        entity.Property(user => user.ShowBio)
            .HasDefaultValue(true);

        entity.Property(user => user.ShowBroadLocation)
            .HasDefaultValue(false);

        entity.Property(user => user.ShowPreferredActivities)
            .HasDefaultValue(true);

        entity.Property(user => user.ShowPace)
            .HasDefaultValue(false);

        entity.Property(user => user.ShowSkillLevel)
            .HasDefaultValue(false);

        entity.Property(user => user.ProfileImageBlobName)
            .HasMaxLength(500);

        entity.Property(user => user.ProfileImageFileName)
            .HasMaxLength(260);

        entity.Property(user => user.ProfileImageContentType)
            .HasMaxLength(100);

        entity.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("IX_Users_NormalizedEmail");
    }
}

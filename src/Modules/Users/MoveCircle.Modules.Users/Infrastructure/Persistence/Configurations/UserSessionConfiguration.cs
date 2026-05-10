using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSessionEntity>
{
    public void Configure(EntityTypeBuilder<UserSessionEntity> entity)
    {
        entity.ToTable("UserSessions");
        entity.HasKey(session => session.Id);

        entity.Property(session => session.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        entity.HasOne(session => session.User)
            .WithMany(user => user.Sessions)
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(session => session.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_UserSessions_TokenHash");
    }
}

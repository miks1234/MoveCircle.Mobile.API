using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Configurations;

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<UserTokenEntity>
{
    public void Configure(EntityTypeBuilder<UserTokenEntity> entity)
    {
        entity.ToTable("UserTokens");
        entity.HasKey(token => token.Id);

        entity.Property(token => token.Purpose)
            .IsRequired()
            .HasMaxLength(80);

        entity.Property(token => token.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        entity.HasOne(token => token.User)
            .WithMany(user => user.Tokens)
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(token => new { token.UserId, token.Purpose, token.TokenHash })
            .HasDatabaseName("IX_UserTokens_UserId_Purpose_TokenHash");
    }
}

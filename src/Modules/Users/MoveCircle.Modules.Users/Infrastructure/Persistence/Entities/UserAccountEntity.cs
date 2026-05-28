namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

public sealed class UserAccountEntity
{
    public Guid Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string NormalizedEmail { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public string? PasswordHash { get; set; }

    public DateTimeOffset? EmailConfirmedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public DateTimeOffset? LastSignedInAtUtc { get; set; }

    public string? ProfileImageBlobName { get; set; }

    public string? ProfileImageFileName { get; set; }

    public string? ProfileImageContentType { get; set; }

    public long? ProfileImageLength { get; set; }

    public DateTimeOffset? ProfileImageUpdatedAtUtc { get; set; }

    public ICollection<UserTokenEntity> Tokens { get; set; } = new List<UserTokenEntity>();

    public ICollection<UserSessionEntity> Sessions { get; set; } = new List<UserSessionEntity>();

    public ICollection<UserFollowEntity> Following { get; set; } = new List<UserFollowEntity>();

    public ICollection<UserFollowEntity> Followers { get; set; } = new List<UserFollowEntity>();
}

namespace MoveCircle.Modules.Users.Application;

public interface IUserProfileDetailsService
{
    Task<UserProfileDetailsResponse?> GetAsync(
        Guid currentUserId,
        Guid profileUserId,
        CancellationToken cancellationToken);

    Task<UserProfileDetailsResponse?> UpdateAsync(
        Guid userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken);
}

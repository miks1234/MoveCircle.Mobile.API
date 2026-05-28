namespace MoveCircle.SharedKernel.Users;

public interface IUserDirectoryReader
{
    Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken);
}

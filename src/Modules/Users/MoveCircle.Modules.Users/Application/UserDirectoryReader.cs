using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.SharedKernel.Users;

namespace MoveCircle.Modules.Users.Application;

internal sealed class UserDirectoryReader : IUserDirectoryReader
{
    private readonly UsersDbContext dbContext;

    public UserDirectoryReader(UsersDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken);
    }
}

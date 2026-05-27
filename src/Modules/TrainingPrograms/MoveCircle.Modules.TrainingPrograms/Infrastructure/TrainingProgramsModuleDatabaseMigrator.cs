using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.TrainingPrograms.Infrastructure.Persistence;

namespace MoveCircle.Modules.TrainingPrograms.Infrastructure;

internal sealed class TrainingProgramsModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly TrainingProgramsDbContext dbContext;

    public TrainingProgramsModuleDatabaseMigrator(TrainingProgramsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "TrainingPrograms";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}

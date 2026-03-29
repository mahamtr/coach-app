using CoachApp.Modules.Activities;
using CoachApp.Modules.Activities.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class ImportedActivityRepository(AppDbContext dbContext) : IImportedActivityRepository
{
    public async Task<ImportedActivity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Activities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(ImportedActivity entity, CancellationToken cancellationToken = default)
    {
        dbContext.Activities.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(ImportedActivity entity)
    {
        dbContext.Activities.Remove(entity);
    }

    public async Task<IReadOnlyList<ImportedActivity>> ListForAthleteAndPlannedWorkoutIdsAsync(
        string athleteId,
        IReadOnlyCollection<string> plannedWorkoutIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Activities
            .Where(x => x.AthleteId == athleteId &&
                        x.PlannedWorkoutId != null &&
                        plannedWorkoutIds.Contains(x.PlannedWorkoutId))
            .ToListAsync(cancellationToken);
    }
}

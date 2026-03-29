using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AthleteGoalRepository(AppDbContext dbContext) : IAthleteGoalRepository
{
    public async Task<AthleteGoal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteGoals.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(AthleteGoal entity, CancellationToken cancellationToken = default)
    {
        dbContext.AthleteGoals.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(AthleteGoal entity)
    {
        dbContext.AthleteGoals.Remove(entity);
    }

    public async Task<IReadOnlyList<AthleteGoal>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteGoals
            .Where(x => x.AthleteId == athleteId)
            .OrderBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }
}

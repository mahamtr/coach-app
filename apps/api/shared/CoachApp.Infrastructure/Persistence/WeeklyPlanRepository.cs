using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class WeeklyPlanRepository(AppDbContext dbContext) : IWeeklyPlanRepository
{
    public async Task<WeeklyPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.WeeklyPlans.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(WeeklyPlan entity, CancellationToken cancellationToken = default)
    {
        dbContext.WeeklyPlans.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(WeeklyPlan entity)
    {
        dbContext.WeeklyPlans.Remove(entity);
    }

    public async Task<WeeklyPlan> GetCurrentForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.WeeklyPlans
            .Where(x => x.AthleteId == athleteId && x.IsCurrent)
            .OrderByDescending(x => x.Version)
            .FirstAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WeeklyPlan>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.WeeklyPlans
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.Version)
            .ToListAsync(cancellationToken);
    }
}

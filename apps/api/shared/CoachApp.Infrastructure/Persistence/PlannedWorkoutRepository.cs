using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class PlannedWorkoutRepository(AppDbContext dbContext) : IPlannedWorkoutRepository
{
    public async Task<PlannedWorkout?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.PlannedWorkouts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(PlannedWorkout entity, CancellationToken cancellationToken = default)
    {
        dbContext.PlannedWorkouts.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(PlannedWorkout entity)
    {
        dbContext.PlannedWorkouts.Remove(entity);
    }

    public async Task<IReadOnlyList<PlannedWorkout>> ListForWeeklyPlanAsync(string weeklyPlanId, CancellationToken cancellationToken = default)
    {
        return await dbContext.PlannedWorkouts
            .Where(x => x.WeeklyPlanId == weeklyPlanId)
            .OrderBy(x => x.ScheduledUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlannedWorkout>> ListUpcomingForWeeklyPlanAsync(
        string athleteId,
        string weeklyPlanId,
        int take,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PlannedWorkouts
            .Where(x => x.AthleteId == athleteId && x.WeeklyPlanId == weeklyPlanId)
            .OrderBy(x => x.ScheduledUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlannedWorkout>> ListForAthleteInDateRangeAsync(
        string athleteId,
        string weeklyPlanId,
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PlannedWorkouts
            .Where(x => x.AthleteId == athleteId &&
                        x.WeeklyPlanId == weeklyPlanId &&
                        DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) >= start &&
                        DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) <= end)
            .OrderBy(x => x.ScheduledUtc)
            .ToListAsync(cancellationToken);
    }
}

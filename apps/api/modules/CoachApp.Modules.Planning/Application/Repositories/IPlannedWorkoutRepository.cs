using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IPlannedWorkoutRepository : IGenericRepository<PlannedWorkout, Guid>
{
    Task<IReadOnlyList<PlannedWorkout>> ListForWeeklyPlanAsync(string weeklyPlanId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlannedWorkout>> ListUpcomingForWeeklyPlanAsync(
        string athleteId,
        string weeklyPlanId,
        int take,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlannedWorkout>> ListForAthleteInDateRangeAsync(
        string athleteId,
        string weeklyPlanId,
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken = default);
}

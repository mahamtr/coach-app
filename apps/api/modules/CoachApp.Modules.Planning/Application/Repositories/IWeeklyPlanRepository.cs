using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IWeeklyPlanRepository : IGenericRepository<WeeklyPlan, Guid>
{
    Task<WeeklyPlan> GetCurrentForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeeklyPlan>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

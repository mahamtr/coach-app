using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IAthleteGoalRepository : IGenericRepository<AthleteGoal, Guid>
{
    Task<IReadOnlyList<AthleteGoal>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

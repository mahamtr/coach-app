using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Activities.Application.Repositories;

public interface IImportedActivityRepository : IGenericRepository<ImportedActivity, Guid>
{
    Task<IReadOnlyList<ImportedActivity>> ListForAthleteAndPlannedWorkoutIdsAsync(
        string athleteId,
        IReadOnlyCollection<string> plannedWorkoutIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ImportedActivity>> ListForAthleteInDateRangeAsync(
        string athleteId,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken = default);
}

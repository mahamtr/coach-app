using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IAthleteEventRepository : IGenericRepository<AthleteEvent, Guid>
{
    Task<IReadOnlyList<AthleteEvent>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AthleteEvent>> ListForAthleteInDateRangeAsync(
        string athleteId,
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken = default);
}

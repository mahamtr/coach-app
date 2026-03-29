using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IAvailabilityBlockRepository : IGenericRepository<AvailabilityBlock, Guid>
{
    Task<IReadOnlyList<AvailabilityBlock>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

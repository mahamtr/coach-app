using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Ingestion.Application.Repositories;

public interface ISyncJobRepository : IGenericRepository<SyncJob, Guid>
{
    Task<SyncJob?> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

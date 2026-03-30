using CoachApp.Modules.Ingestion;
using CoachApp.Modules.Ingestion.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class SyncJobRepository(AppDbContext dbContext) : ISyncJobRepository
{
    public async Task<SyncJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.SyncJobs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(SyncJob entity, CancellationToken cancellationToken = default)
    {
        dbContext.SyncJobs.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(SyncJob entity)
    {
        dbContext.SyncJobs.Remove(entity);
    }

    public async Task<SyncJob?> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.SyncJobs
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.CreatedUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

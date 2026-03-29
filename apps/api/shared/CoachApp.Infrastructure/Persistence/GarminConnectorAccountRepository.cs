using CoachApp.Modules.Connectors;
using CoachApp.Modules.Connectors.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class GarminConnectorAccountRepository(AppDbContext dbContext) : IGarminConnectorAccountRepository
{
    public async Task<GarminConnectorAccount> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GarminConnectorAccounts
            .Where(x => x.ExternalAthleteId == athleteId)
            .OrderByDescending(x => x.LastSuccessfulSyncUtc)
            .FirstAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GarminConnectorAccount>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GarminConnectorAccounts
            .Where(x => x.ExternalAthleteId == athleteId)
            .OrderByDescending(x => x.LastSuccessfulSyncUtc)
            .ToListAsync(cancellationToken);
    }
}

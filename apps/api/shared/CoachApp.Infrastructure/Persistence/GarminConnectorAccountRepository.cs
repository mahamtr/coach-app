using CoachApp.Modules.Connectors;
using CoachApp.Modules.Connectors.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class GarminConnectorAccountRepository(AppDbContext dbContext) : IGarminConnectorAccountRepository
{
    public async Task<GarminConnectorAccount> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GarminConnectorAccounts
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.LastSuccessfulSyncUtc)
            .FirstAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GarminConnectorAccount>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.GarminConnectorAccounts
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.LastSuccessfulSyncUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<GarminConnectorAccount?> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.GarminConnectorAccounts.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<GarminConnectorAccount>> ListConnectedAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.GarminConnectorAccounts
            .Where(x => x.UserId != Guid.Empty && x.IsConnected && !x.IsPaused && x.AuthState == "Authenticated" && x.AthleteId != string.Empty)
            .ToListAsync(cancellationToken);
    }
}

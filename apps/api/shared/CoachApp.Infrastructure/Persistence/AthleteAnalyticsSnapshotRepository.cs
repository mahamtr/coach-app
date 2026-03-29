using CoachApp.Modules.Analytics;
using CoachApp.Modules.Analytics.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AthleteAnalyticsSnapshotRepository(AppDbContext dbContext) : IAthleteAnalyticsSnapshotRepository
{
    public async Task<AthleteAnalyticsSnapshot> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AnalyticsSnapshots
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.Day)
            .FirstAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AthleteAnalyticsSnapshot>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AnalyticsSnapshots
            .Where(x => x.AthleteId == athleteId)
            .OrderBy(x => x.Day)
            .ToListAsync(cancellationToken);
    }
}

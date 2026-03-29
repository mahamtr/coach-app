using CoachApp.Modules.Analytics;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure;

public static class AnalyticsQueries
{
    public static Task<List<AthleteAnalyticsSnapshot>> GetRecentSnapshotsAsync(
        AppDbContext dbContext,
        string athleteId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.AnalyticsSnapshots
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.Day)
            .Take(7)
            .ToListAsync(cancellationToken);
    }

    public static Task<List<AthleteAnalyticsSnapshot>> GetWindowAsync(
        AppDbContext dbContext,
        string athleteId,
        int days,
        CancellationToken cancellationToken = default)
    {
        return dbContext.AnalyticsSnapshots
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.Day)
            .Take(days)
            .OrderBy(x => x.Day)
            .ToListAsync(cancellationToken);
    }
}

namespace CoachApp.Modules.Analytics.Application.Repositories;

public interface IAthleteAnalyticsSnapshotRepository
{
    Task<AthleteAnalyticsSnapshot> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AthleteAnalyticsSnapshot>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

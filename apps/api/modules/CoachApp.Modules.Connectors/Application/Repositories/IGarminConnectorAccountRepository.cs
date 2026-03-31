namespace CoachApp.Modules.Connectors.Application.Repositories;

public interface IGarminConnectorAccountRepository
{
    Task<GarminConnectorAccount> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GarminConnectorAccount>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<GarminConnectorAccount?> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GarminConnectorAccount>> ListConnectedAsync(CancellationToken cancellationToken = default);
}

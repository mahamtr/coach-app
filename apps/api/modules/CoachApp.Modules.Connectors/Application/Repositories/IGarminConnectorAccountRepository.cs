namespace CoachApp.Modules.Connectors.Application.Repositories;

public interface IGarminConnectorAccountRepository
{
    Task<GarminConnectorAccount> GetLatestForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GarminConnectorAccount>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

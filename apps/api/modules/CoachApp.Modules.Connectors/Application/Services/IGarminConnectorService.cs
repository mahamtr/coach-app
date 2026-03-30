namespace CoachApp.Modules.Connectors.Application.Services;

public interface IGarminConnectorService
{
    Task<GarminLoginResult> StartLoginAsync(string athleteId, string email, string password, bool isChinaAccount, CancellationToken cancellationToken);
    Task<GarminLoginResult> CompleteMfaAsync(string athleteId, string code, CancellationToken cancellationToken);
    Task<GarminSyncExecutionResult> RunBackfillAsync(string athleteId, CancellationToken cancellationToken);
    Task<GarminSyncExecutionResult> RunIncrementalSyncAsync(string athleteId, CancellationToken cancellationToken);
    Task<GarminPauseResult> SetPausedAsync(string athleteId, bool isPaused, CancellationToken cancellationToken);
    Task<GarminPublishingExecutionResult> RetryPublishingJobAsync(Guid publishingJobId, CancellationToken cancellationToken);
}

public sealed record GarminLoginResult(
    Guid ConnectorId,
    string AuthState,
    bool IsConnected,
    bool RequiresMfa,
    string Message);

public sealed record GarminSyncExecutionResult(
    Guid ConnectorId,
    string SyncType,
    string Status,
    DateTimeOffset? LastSuccessfulSyncUtc,
    string Message);

public sealed record GarminPauseResult(
    Guid ConnectorId,
    bool IsPaused,
    string Status,
    string Message);

public sealed record GarminPublishingExecutionResult(
    Guid PublishingJobId,
    string Status,
    int AttemptCount,
    string Message);

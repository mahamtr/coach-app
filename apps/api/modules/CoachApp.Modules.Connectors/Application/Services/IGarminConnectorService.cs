namespace CoachApp.Modules.Connectors.Application.Services;

public interface IGarminConnectorService
{
    Task<GarminLoginResult> StartLoginAsync(Guid userId, string email, string password, bool isChinaAccount, CancellationToken cancellationToken);
    Task<GarminLoginResult> CompleteMfaAsync(Guid userId, string code, CancellationToken cancellationToken);
    Task<GarminSyncExecutionResult> RunBackfillAsync(Guid userId, CancellationToken cancellationToken);
    Task<GarminSyncExecutionResult> RunIncrementalSyncAsync(Guid userId, CancellationToken cancellationToken);
    Task<GarminPauseResult> SetPausedAsync(Guid userId, bool isPaused, CancellationToken cancellationToken);
    Task<GarminPublishingExecutionResult> RetryPublishingJobAsync(Guid publishingJobId, Guid userId, CancellationToken cancellationToken);
    Task RunIncrementalBackgroundAsync(Guid userId, CancellationToken cancellationToken);
    Task RunIncrementalForAllUsersAsync(CancellationToken cancellationToken);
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

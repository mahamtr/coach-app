using CoachApp.Modules.Connectors.Application.Repositories;
using CoachApp.Modules.Connectors.Application.Services;
using CoachApp.Modules.Ingestion.Application.Repositories;
using CoachApp.Modules.Publishing.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Connectors.Application.ConnectorStatus;

public sealed record GetConnectorsQuery(string AthleteId) : IRequest<ConnectorsResult>;

public sealed record ConnectorsResult(
    IReadOnlyList<ConnectorStatusResult> Connectors,
    IReadOnlyList<PublishingStatusResult> Publishing);

public sealed record ConnectorStatusResult(
    Guid Id,
    string Connector,
    string Status,
    string AuthState,
    bool IsPaused,
    DateTimeOffset? LastSuccessfulSyncUtc,
    DateTimeOffset? LastAttemptedSyncUtc,
    string CapabilitySummary,
    string LastFailureCode,
    string LastFailureMessage,
    SyncJobStatusResult? CurrentSyncJob);

public sealed record SyncJobStatusResult(
    Guid Id,
    string SyncType,
    string Domain,
    string Status,
    int AttemptCount,
    string LastError,
    DateTimeOffset? StartedUtc,
    DateTimeOffset? CompletedUtc);

public sealed record PublishingStatusResult(
    Guid Id,
    string ArtifactType,
    string TargetId,
    string Status,
    string ExternalArtifactId,
    string ExternalScheduleId,
    int AttemptCount,
    DateTimeOffset? LastAttemptUtc,
    string LastMessage,
    string LastFailureCode,
    string LastFailureMessage);

public sealed class GetConnectorsQueryHandler(
    IGarminConnectorAccountRepository garminConnectorAccountRepository,
    ISyncJobRepository syncJobRepository,
    IPublishingJobRepository publishingJobRepository) : IRequestHandler<GetConnectorsQuery, ConnectorsResult>
{
    public async Task<ConnectorsResult> Handle(GetConnectorsQuery request, CancellationToken cancellationToken)
    {
        var connectors = await garminConnectorAccountRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var publishing = await publishingJobRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var latestSyncJob = await syncJobRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);

        return new ConnectorsResult(
            connectors.Select(x => new ConnectorStatusResult(
                x.Id,
                "Garmin",
                x.Status,
                x.AuthState,
                x.IsPaused,
                x.LastSuccessfulSyncUtc,
                x.LastAttemptedSyncUtc,
                x.CapabilitySummary,
                x.LastFailureCode,
                x.LastFailureMessage,
                latestSyncJob is not null
                    ? new SyncJobStatusResult(latestSyncJob.Id, latestSyncJob.SyncType, latestSyncJob.Domain, latestSyncJob.Status, latestSyncJob.AttemptCount, latestSyncJob.LastError, latestSyncJob.StartedUtc, latestSyncJob.CompletedUtc)
                    : null)).ToList(),
            publishing.Select(x => new PublishingStatusResult(
                x.Id,
                x.ArtifactType,
                x.TargetId,
                x.Status,
                x.ExternalArtifactId,
                x.ExternalScheduleId,
                x.AttemptCount,
                x.LastAttemptUtc,
                x.LastMessage,
                x.LastFailureCode,
                x.LastFailureMessage)).ToList());
    }
}

public sealed record StartGarminLoginCommand(string AthleteId, string Email, string Password, bool IsChinaAccount) : IRequest<GarminLoginResult>;

public sealed class StartGarminLoginCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<StartGarminLoginCommand, GarminLoginResult>
{
    public Task<GarminLoginResult> Handle(StartGarminLoginCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.StartLoginAsync(request.AthleteId, request.Email, request.Password, request.IsChinaAccount, cancellationToken);
    }
}

public sealed record CompleteGarminMfaCommand(string AthleteId, string Code) : IRequest<GarminLoginResult>;

public sealed class CompleteGarminMfaCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<CompleteGarminMfaCommand, GarminLoginResult>
{
    public Task<GarminLoginResult> Handle(CompleteGarminMfaCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.CompleteMfaAsync(request.AthleteId, request.Code, cancellationToken);
    }
}

public sealed record TriggerGarminBackfillCommand(string AthleteId) : IRequest<GarminSyncExecutionResult>;

public sealed class TriggerGarminBackfillCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<TriggerGarminBackfillCommand, GarminSyncExecutionResult>
{
    public Task<GarminSyncExecutionResult> Handle(TriggerGarminBackfillCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RunBackfillAsync(request.AthleteId, cancellationToken);
    }
}

public sealed record SyncConnectorCommand(string AthleteId) : IRequest<GarminSyncExecutionResult>;

public sealed class SyncConnectorCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<SyncConnectorCommand, GarminSyncExecutionResult>
{
    public Task<GarminSyncExecutionResult> Handle(SyncConnectorCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RunIncrementalSyncAsync(request.AthleteId, cancellationToken);
    }
}

public sealed record SetGarminPausedCommand(string AthleteId, bool IsPaused) : IRequest<GarminPauseResult>;

public sealed class SetGarminPausedCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<SetGarminPausedCommand, GarminPauseResult>
{
    public Task<GarminPauseResult> Handle(SetGarminPausedCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.SetPausedAsync(request.AthleteId, request.IsPaused, cancellationToken);
    }
}

public sealed record RetryPublishingJobCommand(Guid PublishingJobId) : IRequest<GarminPublishingExecutionResult>;

public sealed class RetryPublishingJobCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<RetryPublishingJobCommand, GarminPublishingExecutionResult>
{
    public Task<GarminPublishingExecutionResult> Handle(RetryPublishingJobCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RetryPublishingJobAsync(request.PublishingJobId, cancellationToken);
    }
}

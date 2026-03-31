using CoachApp.Modules.Connectors.Application.Repositories;
using CoachApp.Modules.Connectors.Application.Services;
using CoachApp.Modules.Ingestion.Application.Repositories;
using CoachApp.Modules.Publishing.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Connectors.Application.ConnectorStatus;

public sealed record GetConnectorsQuery(Guid UserId, string AthleteId) : IRequest<ConnectorsResult>;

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
    string Cursor,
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
        IReadOnlyList<GarminConnectorAccount> connectors;
        if (request.UserId == Guid.Empty)
        {
            connectors = Array.Empty<GarminConnectorAccount>();
        }
        else
        {
            var connector = await garminConnectorAccountRepository.GetForUserAsync(request.UserId, cancellationToken);
            connectors = connector is null ? Array.Empty<GarminConnectorAccount>() : [connector];
        }
        var publishing = string.IsNullOrWhiteSpace(request.AthleteId)
            ? []
            : await publishingJobRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var latestSyncJob = string.IsNullOrWhiteSpace(request.AthleteId)
            ? null
            : await syncJobRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);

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
                    ? new SyncJobStatusResult(latestSyncJob.Id, latestSyncJob.SyncType, latestSyncJob.Domain, latestSyncJob.Cursor, latestSyncJob.Status, latestSyncJob.AttemptCount, latestSyncJob.LastError, latestSyncJob.StartedUtc, latestSyncJob.CompletedUtc)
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

public sealed record StartGarminLoginCommand(Guid UserId, string Email, string Password, bool IsChinaAccount) : IRequest<GarminLoginResult>;

public sealed class StartGarminLoginCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<StartGarminLoginCommand, GarminLoginResult>
{
    public Task<GarminLoginResult> Handle(StartGarminLoginCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.StartLoginAsync(request.UserId, request.Email, request.Password, request.IsChinaAccount, cancellationToken);
    }
}

public sealed record CompleteGarminMfaCommand(Guid UserId, string Code) : IRequest<GarminLoginResult>;

public sealed class CompleteGarminMfaCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<CompleteGarminMfaCommand, GarminLoginResult>
{
    public Task<GarminLoginResult> Handle(CompleteGarminMfaCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.CompleteMfaAsync(request.UserId, request.Code, cancellationToken);
    }
}

public sealed record TriggerGarminBackfillCommand(Guid UserId) : IRequest<GarminSyncExecutionResult>;

public sealed class TriggerGarminBackfillCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<TriggerGarminBackfillCommand, GarminSyncExecutionResult>
{
    public Task<GarminSyncExecutionResult> Handle(TriggerGarminBackfillCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RunBackfillAsync(request.UserId, cancellationToken);
    }
}

public sealed record SyncConnectorCommand(Guid UserId) : IRequest<GarminSyncExecutionResult>;

public sealed class SyncConnectorCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<SyncConnectorCommand, GarminSyncExecutionResult>
{
    public Task<GarminSyncExecutionResult> Handle(SyncConnectorCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RunIncrementalSyncAsync(request.UserId, cancellationToken);
    }
}

public sealed record SetGarminPausedCommand(Guid UserId, bool IsPaused) : IRequest<GarminPauseResult>;

public sealed class SetGarminPausedCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<SetGarminPausedCommand, GarminPauseResult>
{
    public Task<GarminPauseResult> Handle(SetGarminPausedCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.SetPausedAsync(request.UserId, request.IsPaused, cancellationToken);
    }
}

public sealed record RetryPublishingJobCommand(Guid PublishingJobId, Guid UserId) : IRequest<GarminPublishingExecutionResult>;

public sealed class RetryPublishingJobCommandHandler(
    IGarminConnectorService garminConnectorService) : IRequestHandler<RetryPublishingJobCommand, GarminPublishingExecutionResult>
{
    public Task<GarminPublishingExecutionResult> Handle(RetryPublishingJobCommand request, CancellationToken cancellationToken)
    {
        return garminConnectorService.RetryPublishingJobAsync(request.PublishingJobId, request.UserId, cancellationToken);
    }
}

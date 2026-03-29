using CoachApp.Modules.Connectors.Application.Repositories;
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
    DateTimeOffset LastSuccessfulSyncUtc,
    string CapabilitySummary);

public sealed record PublishingStatusResult(
    Guid Id,
    string ArtifactType,
    string TargetId,
    string Status,
    int AttemptCount,
    DateTimeOffset? LastAttemptUtc,
    string LastMessage);

public sealed class GetConnectorsQueryHandler(
    IGarminConnectorAccountRepository garminConnectorAccountRepository,
    IPublishingJobRepository publishingJobRepository) : IRequestHandler<GetConnectorsQuery, ConnectorsResult>
{
    public async Task<ConnectorsResult> Handle(GetConnectorsQuery request, CancellationToken cancellationToken)
    {
        var connectors = await garminConnectorAccountRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var publishing = await publishingJobRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);

        return new ConnectorsResult(
            connectors.Select(x => new ConnectorStatusResult(x.Id, "Garmin", x.Status, x.LastSuccessfulSyncUtc, x.CapabilitySummary)).ToList(),
            publishing.Select(x => new PublishingStatusResult(x.Id, x.ArtifactType, x.TargetId, x.Status, x.AttemptCount, x.LastAttemptUtc, x.LastMessage)).ToList());
    }
}

public sealed record SyncConnectorCommand(string AthleteId) : IRequest<SyncConnectorResult>;

public sealed record SyncConnectorResult(Guid Id, DateTimeOffset LastSuccessfulSyncUtc);

public sealed class SyncConnectorCommandHandler(
    IGarminConnectorAccountRepository garminConnectorAccountRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<SyncConnectorCommand, SyncConnectorResult>
{
    public async Task<SyncConnectorResult> Handle(SyncConnectorCommand request, CancellationToken cancellationToken)
    {
        var connector = await garminConnectorAccountRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);
        var syncUtc = DateTimeOffset.UtcNow;
        connector.LastSuccessfulSyncUtc = syncUtc;
        connector.UpdatedUtc = syncUtc;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new SyncConnectorResult(connector.Id, syncUtc);
    }
}

public sealed record RetryPublishingJobCommand(Guid PublishingJobId) : IRequest<RetryPublishingJobResult>;

public sealed record RetryPublishingJobResult(Guid Id, string Status, int AttemptCount, string LastMessage);

public sealed class RetryPublishingJobCommandHandler(
    IPublishingJobRepository publishingJobRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<RetryPublishingJobCommand, RetryPublishingJobResult>
{
    public async Task<RetryPublishingJobResult> Handle(RetryPublishingJobCommand request, CancellationToken cancellationToken)
    {
        var job = await publishingJobRepository.GetByIdAsync(request.PublishingJobId, cancellationToken)
            ?? throw new InvalidOperationException($"Publishing job {request.PublishingJobId} was not found.");
        job.AttemptCount += 1;
        job.Status = "Published";
        job.LastAttemptUtc = DateTimeOffset.UtcNow;
        job.LastMessage = "Retry succeeded through deterministic publish simulation.";
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RetryPublishingJobResult(job.Id, job.Status, job.AttemptCount, job.LastMessage);
    }
}

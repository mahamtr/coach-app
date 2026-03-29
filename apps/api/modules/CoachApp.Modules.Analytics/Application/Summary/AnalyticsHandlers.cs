using CoachApp.Modules.Analytics.Application.Repositories;
using MediatR;

namespace CoachApp.Modules.Analytics.Application.Summary;

public sealed record GetAnalyticsSnapshotsQuery(string AthleteId) : IRequest<IReadOnlyList<AnalyticsSnapshotResult>>;

public sealed record AnalyticsSnapshotResult(
    string Day,
    int Fitness,
    int Fatigue,
    int Form,
    int Readiness,
    int PlannedLoad,
    int CompletedLoad,
    decimal CompliancePercent,
    string Provenance);

public sealed class GetAnalyticsSnapshotsQueryHandler(
    IAthleteAnalyticsSnapshotRepository athleteAnalyticsSnapshotRepository) : IRequestHandler<GetAnalyticsSnapshotsQuery, IReadOnlyList<AnalyticsSnapshotResult>>
{
    public async Task<IReadOnlyList<AnalyticsSnapshotResult>> Handle(GetAnalyticsSnapshotsQuery request, CancellationToken cancellationToken)
    {
        var snapshots = await athleteAnalyticsSnapshotRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        return snapshots.Select(x => new AnalyticsSnapshotResult(
            x.Day.ToString("yyyy-MM-dd"),
            x.Fitness,
            x.Fatigue,
            x.Form,
            x.Readiness,
            x.PlannedLoad,
            x.CompletedLoad,
            x.CompliancePercent,
            x.Provenance.ToString()))
            .ToList();
    }
}

public sealed record GetAnalyticsSummaryQuery(string AthleteId) : IRequest<AnalyticsSummaryResult>;

public sealed record AnalyticsSummaryResult(string Headline, AnalyticsSummaryMetricsResult Metrics);

public sealed record AnalyticsSummaryMetricsResult(
    int Fitness,
    int Fatigue,
    int Form,
    int Readiness,
    int PlannedLoad,
    int CompletedLoad);

public sealed class GetAnalyticsSummaryQueryHandler(
    IAthleteAnalyticsSnapshotRepository athleteAnalyticsSnapshotRepository) : IRequestHandler<GetAnalyticsSummaryQuery, AnalyticsSummaryResult>
{
    public async Task<AnalyticsSummaryResult> Handle(GetAnalyticsSummaryQuery request, CancellationToken cancellationToken)
    {
        var latest = await athleteAnalyticsSnapshotRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);
        return new AnalyticsSummaryResult(
            "You are absorbing load well, but the model flags accumulated bike fatigue relative to sleep debt.",
            new AnalyticsSummaryMetricsResult(
                latest.Fitness,
                latest.Fatigue,
                latest.Form,
                latest.Readiness,
                latest.PlannedLoad,
                latest.CompletedLoad));
    }
}

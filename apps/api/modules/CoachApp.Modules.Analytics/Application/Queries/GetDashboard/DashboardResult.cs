namespace CoachApp.Modules.Analytics.Application.Queries.GetDashboard;

public sealed record DashboardResult(
    DashboardAthleteResult Athlete,
    DashboardHeroResult Hero,
    IReadOnlyList<DashboardMetricResult> Metrics,
    DashboardConnectorResult Connector,
    DashboardPlanResult Plan,
    IReadOnlyList<DashboardUpcomingWorkoutResult> Upcoming);

public sealed record DashboardAthleteResult(
    string DisplayName,
    string PrimarySport,
    string Goal,
    string Location);

public sealed record DashboardHeroResult(string Title, string Meta);

public sealed record DashboardMetricResult(
    string Key,
    string Label,
    string Value,
    string Detail,
    string Provenance);

public sealed record DashboardConnectorResult(
    string Connector,
    string Status,
    DateTimeOffset? LastSuccessfulSyncUtc,
    string CapabilitySummary);

public sealed record DashboardPlanResult(
    Guid Id,
    string Status,
    int PlannedLoad,
    string Summary,
    int Version,
    bool IsApproved);

public sealed record DashboardUpcomingWorkoutResult(
    Guid Id,
    string Title,
    string Sport,
    string Status,
    DateTimeOffset ScheduledUtc,
    int PlannedLoad,
    string PublishingState);

namespace CoachApp.Api.Features.Dashboard;

public sealed record DashboardResponse(
    DashboardAthleteContract Athlete,
    DashboardHeroContract Hero,
    IReadOnlyList<DashboardMetricContract> Metrics,
    DashboardConnectorContract Connector,
    DashboardPlanContract Plan,
    IReadOnlyList<DashboardUpcomingWorkoutContract> Upcoming);

public sealed record DashboardAthleteContract(
    string DisplayName,
    string PrimarySport,
    string Goal,
    string Location);

public sealed record DashboardHeroContract(string Title, string Meta);

public sealed record DashboardMetricContract(
    string Key,
    string Label,
    string Value,
    string Detail,
    string Provenance);

public sealed record DashboardConnectorContract(
    string Connector,
    string Status,
    DateTimeOffset? LastSuccessfulSyncUtc,
    string CapabilitySummary);

public sealed record DashboardPlanContract(
    Guid Id,
    string Status,
    int PlannedLoad,
    string Summary,
    int Version,
    bool IsApproved);

public sealed record DashboardUpcomingWorkoutContract(
    Guid Id,
    string Title,
    string Sport,
    string Status,
    DateTimeOffset ScheduledUtc,
    int PlannedLoad,
    string PublishingState);

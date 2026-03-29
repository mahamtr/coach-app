using CoachApp.Modules.Analytics.Application.Repositories;
using CoachApp.Modules.Connectors.Application.Repositories;
using CoachApp.Modules.Identity.Application.Repositories;
using CoachApp.Modules.Planning.Application.Repositories;
using MediatR;

namespace CoachApp.Modules.Analytics.Application.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler(
    IAthleteProfileRepository athleteProfileRepository,
    IAthleteAnalyticsSnapshotRepository athleteAnalyticsSnapshotRepository,
    IGarminConnectorAccountRepository garminConnectorAccountRepository,
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository) : IRequestHandler<GetDashboardQuery, DashboardResult>
{
    public async Task<DashboardResult> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var profile = await athleteProfileRepository.GetByAthleteIdAsync(request.AthleteId, cancellationToken);
        var latest = await athleteAnalyticsSnapshotRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);
        var connector = await garminConnectorAccountRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);
        var currentPlan = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        var upcoming = await plannedWorkoutRepository.ListUpcomingForWeeklyPlanAsync(
            request.AthleteId,
            currentPlan.Id.ToString(),
            4,
            cancellationToken);

        return new DashboardResult(
            new DashboardAthleteResult(
                profile.DisplayName,
                profile.PrimarySport,
                profile.Goal,
                profile.Location),
            new DashboardHeroResult(
                "Shift Thursday to endurance to protect weekend long run.",
                "Built from load, sleep, soreness, availability, and connector freshness."),
            [
                new DashboardMetricResult("plannedLoad", "Planned Load", latest.PlannedLoad.ToString(), "On target for build week", "AppDerived"),
                new DashboardMetricResult("readiness", "Readiness", latest.Readiness.ToString(), "Sleep debt improving", "AppDerived"),
                new DashboardMetricResult("fitness", "Fitness", latest.Fitness.ToString(), "Trend holding", "AppDerived"),
                new DashboardMetricResult("compliance", "Compliance", $"{latest.CompliancePercent:0}%", "Last 7 days", "AppDerived")
            ],
            new DashboardConnectorResult(
                "Garmin",
                connector.Status,
                connector.LastSuccessfulSyncUtc,
                connector.CapabilitySummary),
            new DashboardPlanResult(
                currentPlan.Id,
                currentPlan.Status,
                currentPlan.PlannedLoad,
                currentPlan.Summary,
                currentPlan.Version,
                currentPlan.IsApproved),
            upcoming.Select(x => new DashboardUpcomingWorkoutResult(
                x.Id,
                x.Title,
                x.Sport,
                x.Status,
                x.ScheduledUtc,
                x.PlannedLoad,
                x.PublishingState))
            .ToList());
    }
}

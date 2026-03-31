using CoachApp.Api.Features;
using CoachApp.Modules.Analytics.Application.Queries.GetDashboard;
using CoachApp.Modules.Identity.Application.Services;
using MediatR;

namespace CoachApp.Api.Features.Dashboard;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(new DashboardResponse(
                    new DashboardAthleteContract(currentUser.Email, string.Empty, "Connect Garmin to start importing real training data.", string.Empty),
                    new DashboardHeroContract("Connect Garmin to start.", "Dashboard will populate after the first sync."),
                    [
                        new DashboardMetricContract("plannedLoad", "Planned Load", "0", "No training data yet", "AppDerived"),
                        new DashboardMetricContract("readiness", "Readiness", "0", "No wellness data yet", "AppDerived"),
                        new DashboardMetricContract("fitness", "Fitness", "0", "No activity data yet", "AppDerived"),
                        new DashboardMetricContract("compliance", "Compliance", "0%", "No plan data yet", "AppDerived")
                    ],
                    new DashboardConnectorContract("Garmin", "NotConnected", null, "activities, wellness, workouts, plans"),
                    new DashboardPlanContract(Guid.Empty, "Draft", 0, "Connect Garmin to generate your first real plan.", 1, false),
                    Array.Empty<DashboardUpcomingWorkoutContract>()));
            }

            var result = await sender.Send(new GetDashboardQuery(currentUser.AthleteId), cancellationToken);

            return Results.Ok(new DashboardResponse(
                new DashboardAthleteContract(
                    result.Athlete.DisplayName,
                    result.Athlete.PrimarySport,
                    result.Athlete.Goal,
                    result.Athlete.Location),
                new DashboardHeroContract(result.Hero.Title, result.Hero.Meta),
                result.Metrics.Select(x => new DashboardMetricContract(
                    x.Key,
                    x.Label,
                    x.Value,
                    x.Detail,
                    x.Provenance))
                .ToList(),
                new DashboardConnectorContract(
                    result.Connector.Connector,
                    result.Connector.Status,
                    result.Connector.LastSuccessfulSyncUtc,
                    result.Connector.CapabilitySummary),
                new DashboardPlanContract(
                    result.Plan.Id,
                    result.Plan.Status,
                    result.Plan.PlannedLoad,
                    result.Plan.Summary,
                    result.Plan.Version,
                    result.Plan.IsApproved),
                result.Upcoming.Select(x => new DashboardUpcomingWorkoutContract(
                    x.Id,
                    x.Title,
                    x.Sport,
                    x.Status,
                    x.ScheduledUtc,
                    x.PlannedLoad,
                    x.PublishingState))
                .ToList()));
        });

        return app;
    }
}

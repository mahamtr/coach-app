using CoachApp.Api.Features;
using CoachApp.Modules.Analytics.Application.Queries.GetDashboard;
using MediatR;

namespace CoachApp.Api.Features.Dashboard;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", async (ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetDashboardQuery(DemoAthlete.Id), cancellationToken);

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

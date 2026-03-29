using CoachApp.Api.Features;
using CoachApp.Modules.Analytics.Application.Summary;
using MediatR;

namespace CoachApp.Api.Features.Analytics;

public static class AnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/analytics/snapshots", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetAnalyticsSnapshotsQuery(DemoAthlete.Id), cancellationToken)));

        app.MapGet("/api/analytics/summary", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetAnalyticsSummaryQuery(DemoAthlete.Id), cancellationToken)));

        return app;
    }
}

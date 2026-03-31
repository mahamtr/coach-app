using CoachApp.Api.Features;
using CoachApp.Modules.Analytics.Application.Summary;
using CoachApp.Modules.Identity.Application.Services;
using MediatR;

namespace CoachApp.Api.Features.Analytics;

public static class AnalyticsEndpoints
{
    public static IEndpointRouteBuilder MapAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/analytics/snapshots", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(Array.Empty<AnalyticsSnapshotResult>());
            }

            return Results.Ok(await sender.Send(new GetAnalyticsSnapshotsQuery(currentUser.AthleteId), cancellationToken));
        });

        app.MapGet("/api/analytics/summary", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(new AnalyticsSummaryResult(
                    "Connect Garmin to build your first analytics summary.",
                    new AnalyticsSummaryMetricsResult(0, 0, 0, 0, 0, 0)));
            }

            return Results.Ok(await sender.Send(new GetAnalyticsSummaryQuery(currentUser.AthleteId), cancellationToken));
        });

        return app;
    }
}

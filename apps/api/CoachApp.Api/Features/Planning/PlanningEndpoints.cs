using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;
using CoachApp.Modules.Planning.Application.Plans;
using CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;
using MediatR;

namespace CoachApp.Api.Features.Planning;

public static class PlanningEndpoints
{
    public static IEndpointRouteBuilder MapPlanningEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/planning/week", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                var weekStart = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
                return Results.Ok(new PlanningWeekResponse(
                    new PlanningWeekCurrentContract(Guid.Empty, weekStart, "Draft", "Connect Garmin to generate your first real plan.", 0, 1, false, "No athlete profile exists yet."),
                    [new PlanningWeekVersionContract(Guid.Empty, weekStart, "Draft", "Connect Garmin to generate your first real plan.", 0, 1, true, false)],
                    Array.Empty<PlanningWeekWorkoutContract>()));
            }

            var result = await sender.Send(new GetPlanningWeekQuery(currentUser.AthleteId), cancellationToken);

            return Results.Ok(new PlanningWeekResponse(
                new PlanningWeekCurrentContract(
                    result.Current.Id,
                    result.Current.WeekStart,
                    result.Current.Status,
                    result.Current.Summary,
                    result.Current.PlannedLoad,
                    result.Current.Version,
                    result.Current.IsApproved,
                    result.Current.Rationale),
                result.Versions.Select(x => new PlanningWeekVersionContract(
                    x.Id,
                    x.WeekStart,
                    x.Status,
                    x.Summary,
                    x.PlannedLoad,
                    x.Version,
                    x.IsCurrent,
                    x.IsApproved))
                .ToList(),
                result.Workouts.Select(x => new PlanningWeekWorkoutContract(
                    x.Id,
                    x.Title,
                    x.Sport,
                    x.ScheduledUtc,
                    x.PlannedLoad,
                    x.Status,
                    x.PublishingState))
                .ToList()));
        });

        app.MapPost("/api/planning/week/approve", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before approving plans." });
            }

            var result = await sender.Send(new ApproveWeeklyPlanCommand(currentUser.AthleteId), cancellationToken);
            return Results.Ok(new ApproveWeeklyPlanResponse(result.Id, result.Status, result.IsApproved));
        });

        app.MapPost("/api/planning/week/regenerate", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before regenerating plans." });
            }

            return Results.Ok(await sender.Send(new RegenerateWeeklyPlanCommand(currentUser.AthleteId), cancellationToken));
        });

        app.MapPost("/api/planning/week/adjust-load", async (HttpContext httpContext, ICurrentUserContext currentUserContext, AdjustLoadRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before adjusting plan load." });
            }

            return Results.Ok(await sender.Send(new AdjustWeeklyPlanLoadCommand(currentUser.AthleteId, request.TargetLoad), cancellationToken));
        });

        return app;
    }
}

public sealed record AdjustLoadRequest(int TargetLoad);

using CoachApp.Api.Features;
using CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;
using CoachApp.Modules.Planning.Application.Plans;
using CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;
using MediatR;

namespace CoachApp.Api.Features.Planning;

public static class PlanningEndpoints
{
    public static IEndpointRouteBuilder MapPlanningEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/planning/week", async (ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetPlanningWeekQuery(DemoAthlete.Id), cancellationToken);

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

        app.MapPost("/api/planning/week/approve", async (ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ApproveWeeklyPlanCommand(DemoAthlete.Id), cancellationToken);
            return Results.Ok(new ApproveWeeklyPlanResponse(result.Id, result.Status, result.IsApproved));
        });

        app.MapPost("/api/planning/week/regenerate", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new RegenerateWeeklyPlanCommand(DemoAthlete.Id), cancellationToken)));

        app.MapPost("/api/planning/week/adjust-load", async (AdjustLoadRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new AdjustWeeklyPlanLoadCommand(DemoAthlete.Id, request.TargetLoad), cancellationToken)));

        return app;
    }
}

public sealed record AdjustLoadRequest(int TargetLoad);

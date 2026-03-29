using CoachApp.Api.Features;
using CoachApp.Modules.Planning.Application.Workouts;
using MediatR;

namespace CoachApp.Api.Features.Workouts;

public static class WorkoutEndpoints
{
    public static IEndpointRouteBuilder MapWorkoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workouts/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetWorkoutDetailQuery(id), cancellationToken)));

        app.MapPut("/api/workouts/{id:guid}/move", async (Guid id, MoveWorkoutRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new MoveWorkoutCommand(id, request.TargetDate), cancellationToken)));

        app.MapPost("/api/workouts/{id:guid}/publish", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new PublishWorkoutCommand(id, DemoAthlete.Id), cancellationToken)));

        return app;
    }
}

public sealed record MoveWorkoutRequest(string TargetDate);

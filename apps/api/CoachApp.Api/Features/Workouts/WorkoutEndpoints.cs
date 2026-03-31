using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Planning.Application.Workouts;
using MediatR;

namespace CoachApp.Api.Features.Workouts;

public static class WorkoutEndpoints
{
    public static IEndpointRouteBuilder MapWorkoutEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/workouts/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.NotFound();
            }

            return Results.Ok(await sender.Send(new GetWorkoutDetailQuery(id, currentUser.AthleteId), cancellationToken));
        });

        app.MapPut("/api/workouts/{id:guid}/move", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, MoveWorkoutRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before moving workouts." });
            }

            return Results.Ok(await sender.Send(new MoveWorkoutCommand(id, currentUser.AthleteId, request.TargetDate), cancellationToken));
        });

        app.MapPost("/api/workouts/{id:guid}/publish", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before publishing workouts." });
            }

            return Results.Ok(await sender.Send(new PublishWorkoutCommand(id, currentUser.AthleteId), cancellationToken));
        });

        return app;
    }
}

public sealed record MoveWorkoutRequest(string TargetDate);

using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Planning.Application.GoalsEvents;
using MediatR;

namespace CoachApp.Api.Features.GoalsEvents;

public static class GoalsEventsEndpoints
{
    public static IEndpointRouteBuilder MapGoalsEventsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/goals-events", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(new GoalsEventsResult(Array.Empty<GoalResult>(), Array.Empty<EventResult>()));
            }

            return Results.Ok(await sender.Send(new GetGoalsEventsQuery(currentUser.AthleteId), cancellationToken));
        });

        app.MapPost("/api/goals-events/goals", async (HttpContext httpContext, ICurrentUserContext currentUserContext, CreateGoalRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before creating goals." });
            }

            return Results.Ok(await sender.Send(new CreateGoalCommand(currentUser.AthleteId, request.Title, request.GoalType, request.Status, request.Summary), cancellationToken));
        });

        app.MapPut("/api/goals-events/goals/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, UpdateGoalRequest request, ISender sender, CancellationToken cancellationToken) =>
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

            return Results.Ok(await sender.Send(new UpdateGoalCommand(id, currentUser.AthleteId, request.Title, request.GoalType, request.Status, request.Summary), cancellationToken));
        });

        app.MapDelete("/api/goals-events/goals/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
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

            await sender.Send(new DeleteGoalCommand(id, currentUser.AthleteId), cancellationToken);
            return Results.NoContent();
        });

        app.MapPost("/api/goals-events/events", async (HttpContext httpContext, ICurrentUserContext currentUserContext, CreateEventRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before creating events." });
            }

            return Results.Ok(await sender.Send(new CreateEventCommand(currentUser.AthleteId, request.Title, request.EventType, request.EventDate, request.Priority, request.Location), cancellationToken));
        });

        app.MapPut("/api/goals-events/events/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, UpdateEventRequest request, ISender sender, CancellationToken cancellationToken) =>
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

            return Results.Ok(await sender.Send(new UpdateEventCommand(id, currentUser.AthleteId, request.Title, request.EventType, request.EventDate, request.Priority, request.Location), cancellationToken));
        });

        app.MapDelete("/api/goals-events/events/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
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

            await sender.Send(new DeleteEventCommand(id, currentUser.AthleteId), cancellationToken);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record CreateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record UpdateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record CreateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

public sealed record UpdateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

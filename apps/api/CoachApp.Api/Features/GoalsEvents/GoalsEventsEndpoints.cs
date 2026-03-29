using CoachApp.Api.Features;
using CoachApp.Modules.Planning.Application.GoalsEvents;
using MediatR;

namespace CoachApp.Api.Features.GoalsEvents;

public static class GoalsEventsEndpoints
{
    public static IEndpointRouteBuilder MapGoalsEventsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/goals-events", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetGoalsEventsQuery(DemoAthlete.Id), cancellationToken)));

        app.MapPost("/api/goals-events/goals", async (CreateGoalRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CreateGoalCommand(DemoAthlete.Id, request.Title, request.GoalType, request.Status, request.Summary), cancellationToken)));

        app.MapPut("/api/goals-events/goals/{id:guid}", async (Guid id, UpdateGoalRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateGoalCommand(id, request.Title, request.GoalType, request.Status, request.Summary), cancellationToken)));

        app.MapDelete("/api/goals-events/goals/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteGoalCommand(id), cancellationToken);
            return Results.NoContent();
        });

        app.MapPost("/api/goals-events/events", async (CreateEventRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CreateEventCommand(DemoAthlete.Id, request.Title, request.EventType, request.EventDate, request.Priority, request.Location), cancellationToken)));

        app.MapPut("/api/goals-events/events/{id:guid}", async (Guid id, UpdateEventRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateEventCommand(id, request.Title, request.EventType, request.EventDate, request.Priority, request.Location), cancellationToken)));

        app.MapDelete("/api/goals-events/events/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteEventCommand(id), cancellationToken);
            return Results.NoContent();
        });

        return app;
    }
}

public sealed record CreateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record UpdateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record CreateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

public sealed record UpdateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

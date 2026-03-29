using CoachApp.Api.Features;
using CoachApp.Modules.Activities.Application.ActivityDetails;
using MediatR;

namespace CoachApp.Api.Features.Activities;

public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/activities/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetActivityDetailQuery(id), cancellationToken)));

        return app;
    }
}

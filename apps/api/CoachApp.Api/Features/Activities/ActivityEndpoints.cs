using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Activities.Application.ActivityDetails;
using MediatR;

namespace CoachApp.Api.Features.Activities;

public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/activities/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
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

            return Results.Ok(await sender.Send(new GetActivityDetailQuery(id, currentUser.AthleteId), cancellationToken));
        });

        return app;
    }
}

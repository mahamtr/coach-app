using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Planning.Application.Availability;
using MediatR;

namespace CoachApp.Api.Features.Availability;

public static class AvailabilityEndpoints
{
    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(new AvailabilityResult(Array.Empty<AvailabilityBlockResult>(), Array.Empty<ConstraintNoteResult>()));
            }

            return Results.Ok(await sender.Send(new GetAvailabilityQuery(currentUser.AthleteId), cancellationToken));
        });

        app.MapPut("/api/availability", async (HttpContext httpContext, ICurrentUserContext currentUserContext, UpdateAvailabilityRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before updating availability." });
            }

            return Results.Ok(await sender.Send(new UpdateAvailabilityCommand(request.BlockId, currentUser.AthleteId, request.AvailableMinutes, request.WindowLabel), cancellationToken));
        });

        return app;
    }
}

public sealed record UpdateAvailabilityRequest(Guid BlockId, int AvailableMinutes, string WindowLabel);

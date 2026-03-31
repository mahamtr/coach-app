using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Profile;
using CoachApp.Modules.Identity.Application.Services;
using MediatR;

namespace CoachApp.Api.Features.Profile;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/profile", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(new ProfileResult(Guid.Empty, currentUser.Email, string.Empty, string.Empty, string.Empty, string.Empty, "Metric", "UTC", false));
            }

            return Results.Ok(await sender.Send(new GetProfileQuery(currentUser.AthleteId), cancellationToken));
        });

        app.MapPut("/api/profile", async (HttpContext httpContext, ICurrentUserContext currentUserContext, UpdateProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before editing the athlete profile." });
            }

            return Results.Ok(await sender.Send(new UpdateProfileCommand(currentUser.AthleteId, request.DisplayName, request.Goal, request.Bio, request.Units), cancellationToken));
        });

        return app;
    }
}

public sealed record UpdateProfileRequest(string DisplayName, string Goal, string Bio, string Units);

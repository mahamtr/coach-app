using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Profile;
using MediatR;

namespace CoachApp.Api.Features.Profile;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/profile", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetProfileQuery(DemoAthlete.Id), cancellationToken)));

        app.MapPut("/api/profile", async (UpdateProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateProfileCommand(DemoAthlete.Id, request.DisplayName, request.Goal, request.Bio, request.Units), cancellationToken)));

        return app;
    }
}

public sealed record UpdateProfileRequest(string DisplayName, string Goal, string Bio, string Units);

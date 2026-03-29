using CoachApp.Api.Features;
using CoachApp.Modules.Planning.Application.Availability;
using MediatR;

namespace CoachApp.Api.Features.Availability;

public static class AvailabilityEndpoints
{
    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetAvailabilityQuery(DemoAthlete.Id), cancellationToken)));

        app.MapPut("/api/availability", async (UpdateAvailabilityRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new UpdateAvailabilityCommand(request.BlockId, request.AvailableMinutes, request.WindowLabel), cancellationToken)));

        return app;
    }
}

public sealed record UpdateAvailabilityRequest(Guid BlockId, int AvailableMinutes, string WindowLabel);

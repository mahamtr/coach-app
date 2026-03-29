using CoachApp.Api.Features;
using CoachApp.Modules.Connectors.Application.ConnectorStatus;
using MediatR;

namespace CoachApp.Api.Features.Connectors;

public static class ConnectorsEndpoints
{
    public static IEndpointRouteBuilder MapConnectorsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/connectors", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetConnectorsQuery(DemoAthlete.Id), cancellationToken)));

        app.MapPost("/api/connectors/sync", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new SyncConnectorCommand(DemoAthlete.Id), cancellationToken)));

        app.MapPost("/api/connectors/publishing/{id:guid}/retry", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new RetryPublishingJobCommand(id), cancellationToken)));

        return app;
    }
}

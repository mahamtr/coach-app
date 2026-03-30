using CoachApp.Api.Features;
using CoachApp.Modules.Connectors.Application.ConnectorStatus;
using MediatR;
using System.Net;

namespace CoachApp.Api.Features.Connectors;

public static class ConnectorsEndpoints
{
    public static IEndpointRouteBuilder MapConnectorsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/connectors", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetConnectorsQuery(DemoAthlete.Id), cancellationToken)));

        app.MapPost("/api/connectors/garmin/login", async (StartGarminLoginRequest request, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new StartGarminLoginCommand(DemoAthlete.Id, request.Email, request.Password, request.IsChinaAccount), cancellationToken))));

        app.MapPost("/api/connectors/garmin/mfa", async (CompleteGarminMfaRequest request, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new CompleteGarminMfaCommand(DemoAthlete.Id, request.Code), cancellationToken))));

        app.MapPost("/api/connectors/garmin/backfill", async (ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new TriggerGarminBackfillCommand(DemoAthlete.Id), cancellationToken))));

        app.MapPost("/api/connectors/sync", async (ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new SyncConnectorCommand(DemoAthlete.Id), cancellationToken))));

        app.MapPost("/api/connectors/garmin/pause", async (SetGarminPausedRequest request, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new SetGarminPausedCommand(DemoAthlete.Id, request.IsPaused), cancellationToken))));

        app.MapPost("/api/connectors/publishing/{id:guid}/retry", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            await Execute(async () => Results.Ok(await sender.Send(new RetryPublishingJobCommand(id), cancellationToken))));

        return app;
    }

    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return Results.Json(new { error = "garmin_rate_limited", message = "Garmin rate-limited the request. Wait and retry." }, statusCode: StatusCodes.Status429TooManyRequests);
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { error = "invalid_operation", message = ex.Message });
        }
    }
}

public sealed record StartGarminLoginRequest(string Email, string Password, bool IsChinaAccount);
public sealed record CompleteGarminMfaRequest(string Code);
public sealed record SetGarminPausedRequest(bool IsPaused);

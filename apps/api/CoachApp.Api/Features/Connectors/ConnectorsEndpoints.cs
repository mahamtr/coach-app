using CoachApp.Api.Features;
using CoachApp.Modules.Connectors.Application.ConnectorStatus;
using CoachApp.Modules.Identity.Application.Services;
using MediatR;
using System.Net;

namespace CoachApp.Api.Features.Connectors;

public static class ConnectorsEndpoints
{
    public static IEndpointRouteBuilder MapConnectorsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/connectors", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await sender.Send(new GetConnectorsQuery(currentUser.UserId, currentUser.AthleteId), cancellationToken));
        });

        app.MapPost("/api/connectors/garmin/login", async (HttpContext httpContext, ICurrentUserContext currentUserContext, StartGarminLoginRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new StartGarminLoginCommand(currentUser.UserId, request.Email, request.Password, request.IsChinaAccount), cancellationToken)));
        });

        app.MapPost("/api/connectors/garmin/mfa", async (HttpContext httpContext, ICurrentUserContext currentUserContext, CompleteGarminMfaRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new CompleteGarminMfaCommand(currentUser.UserId, request.Code), cancellationToken)));
        });

        app.MapPost("/api/connectors/garmin/backfill", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new TriggerGarminBackfillCommand(currentUser.UserId), cancellationToken)));
        });

        app.MapPost("/api/connectors/sync", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new SyncConnectorCommand(currentUser.UserId), cancellationToken)));
        });

        app.MapPost("/api/connectors/garmin/pause", async (HttpContext httpContext, ICurrentUserContext currentUserContext, SetGarminPausedRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new SetGarminPausedCommand(currentUser.UserId, request.IsPaused), cancellationToken)));
        });

        app.MapPost("/api/connectors/publishing/{id:guid}/retry", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            return await Execute(async () => Results.Ok(await sender.Send(new RetryPublishingJobCommand(id, currentUser.UserId), cancellationToken)));
        });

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

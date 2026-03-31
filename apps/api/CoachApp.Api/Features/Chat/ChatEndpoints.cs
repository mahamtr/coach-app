using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.AI.Application.Chat;
using MediatR;

namespace CoachApp.Api.Features.Chat;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/chat/threads", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(Array.Empty<ChatThreadResult>());
            }

            return Results.Ok(await sender.Send(new ListChatThreadsQuery(currentUser.AthleteId), cancellationToken));
        });

        app.MapGet("/api/chat/threads/{id:guid}", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, CancellationToken cancellationToken) =>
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

            return Results.Ok(await sender.Send(new GetChatThreadQuery(id, currentUser.AthleteId), cancellationToken));
        });

        app.MapPost("/api/chat/threads/{id:guid}/messages", async (Guid id, HttpContext httpContext, ICurrentUserContext currentUserContext, CreateChatMessageRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.BadRequest(new { error = "invalid_operation", message = "Connect Garmin before using chat." });
            }

            return Results.Ok(await sender.Send(new CreateChatMessageCommand(id, currentUser.AthleteId, request.Content), cancellationToken));
        });

        return app;
    }
}

public sealed record CreateChatMessageRequest(string Content);

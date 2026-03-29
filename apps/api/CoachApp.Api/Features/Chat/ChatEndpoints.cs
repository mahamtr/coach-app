using CoachApp.Api.Features;
using CoachApp.Modules.AI.Application.Chat;
using MediatR;

namespace CoachApp.Api.Features.Chat;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/chat/threads", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListChatThreadsQuery(DemoAthlete.Id), cancellationToken)));

        app.MapGet("/api/chat/threads/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetChatThreadQuery(id), cancellationToken)));

        app.MapPost("/api/chat/threads/{id:guid}/messages", async (Guid id, CreateChatMessageRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new CreateChatMessageCommand(id, DemoAthlete.Id, request.Content), cancellationToken)));

        return app;
    }
}

public sealed record CreateChatMessageRequest(string Content);

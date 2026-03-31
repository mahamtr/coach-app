using CoachApp.Modules.AI.Application.Repositories;
using CoachApp.Modules.AI.Application.Services;
using CoachApp.Modules.Analytics.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.AI.Application.Chat;

public sealed record ListChatThreadsQuery(string AthleteId) : IRequest<IReadOnlyList<ChatThreadResult>>;

public sealed record ChatThreadResult(Guid Id, string Title, DateTimeOffset UpdatedUtc);

public sealed class ListChatThreadsQueryHandler(
    IChatThreadRepository chatThreadRepository) : IRequestHandler<ListChatThreadsQuery, IReadOnlyList<ChatThreadResult>>
{
    public async Task<IReadOnlyList<ChatThreadResult>> Handle(ListChatThreadsQuery request, CancellationToken cancellationToken)
    {
        var threads = await chatThreadRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        return threads.Select(x => new ChatThreadResult(x.Id, x.Title, x.UpdatedUtc)).ToList();
    }
}

public sealed record GetChatThreadQuery(Guid ThreadId, string AthleteId) : IRequest<ChatThreadDetailResult>;

public sealed record ChatThreadDetailResult(Guid Id, string Title, IReadOnlyList<ChatMessageResult> Messages);

public sealed record ChatMessageResult(
    Guid Id,
    string Role,
    string Content,
    string ReferenceType,
    string ReferenceId,
    DateTimeOffset CreatedUtc);

public sealed class GetChatThreadQueryHandler(
    IChatThreadRepository chatThreadRepository,
    IChatMessageRepository chatMessageRepository) : IRequestHandler<GetChatThreadQuery, ChatThreadDetailResult>
{
    public async Task<ChatThreadDetailResult> Handle(GetChatThreadQuery request, CancellationToken cancellationToken)
    {
        var thread = await chatThreadRepository.GetByIdAsync(request.ThreadId, cancellationToken)
            ?? throw new InvalidOperationException($"Chat thread {request.ThreadId} was not found.");
        if (thread.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Chat thread {request.ThreadId} was not found.");
        }
        var messages = await chatMessageRepository.ListForThreadAsync(request.ThreadId.ToString(), cancellationToken);
        return new ChatThreadDetailResult(
            thread.Id,
            thread.Title,
            messages.Select(x => new ChatMessageResult(
                x.Id,
                x.Role,
                x.Content,
                x.ReferenceType,
                x.ReferenceId,
                x.CreatedUtc))
            .ToList());
    }
}

public sealed record CreateChatMessageCommand(Guid ThreadId, string AthleteId, string Content) : IRequest<CreateChatMessageResult>;

public sealed record CreateChatMessageResult(Guid Id, string Content);

public sealed class CreateChatMessageCommandHandler(
    IChatThreadRepository chatThreadRepository,
    IChatMessageRepository chatMessageRepository,
    IAthleteAnalyticsSnapshotRepository athleteAnalyticsSnapshotRepository,
    DeterministicChatReplyService deterministicChatReplyService,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateChatMessageCommand, CreateChatMessageResult>
{
    public async Task<CreateChatMessageResult> Handle(CreateChatMessageCommand request, CancellationToken cancellationToken)
    {
        var thread = await chatThreadRepository.GetByIdAsync(request.ThreadId, cancellationToken)
            ?? throw new InvalidOperationException($"Chat thread {request.ThreadId} was not found.");
        if (thread.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Chat thread {request.ThreadId} was not found.");
        }

        await chatMessageRepository.AddAsync(new ChatMessage
        {
            ChatThreadId = request.ThreadId.ToString(),
            Role = "user",
            Content = request.Content
        }, cancellationToken);

        var analytics = await athleteAnalyticsSnapshotRepository.GetLatestForAthleteAsync(request.AthleteId, cancellationToken);
        var responseContent = deterministicChatReplyService.Build(request.Content, analytics);
        var assistantMessage = new ChatMessage
        {
            ChatThreadId = request.ThreadId.ToString(),
            Role = "assistant",
            Content = $"{responseContent} TODO: Couple this endpoint to OpenAI later while keeping exact metrics query-first.",
            ReferenceType = "Analytics",
            ReferenceId = analytics.Id.ToString()
        };
        await chatMessageRepository.AddAsync(assistantMessage, cancellationToken);
        thread.UpdatedUtc = DateTimeOffset.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new CreateChatMessageResult(assistantMessage.Id, assistantMessage.Content);
    }
}

using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.AI.Application.Repositories;

public interface IChatMessageRepository : IGenericRepository<ChatMessage, Guid>
{
    Task<IReadOnlyList<ChatMessage>> ListForThreadAsync(string chatThreadId, CancellationToken cancellationToken = default);
}

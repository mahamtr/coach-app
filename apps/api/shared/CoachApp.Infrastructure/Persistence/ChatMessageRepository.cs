using CoachApp.Modules.AI;
using CoachApp.Modules.AI.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class ChatMessageRepository(AppDbContext dbContext) : IChatMessageRepository
{
    public async Task<ChatMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatMessages.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(ChatMessage entity, CancellationToken cancellationToken = default)
    {
        dbContext.ChatMessages.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(ChatMessage entity)
    {
        dbContext.ChatMessages.Remove(entity);
    }

    public async Task<IReadOnlyList<ChatMessage>> ListForThreadAsync(string chatThreadId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatMessages
            .Where(x => x.ChatThreadId == chatThreadId)
            .OrderBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }
}

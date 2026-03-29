using CoachApp.Modules.AI;
using CoachApp.Modules.AI.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class ChatThreadRepository(AppDbContext dbContext) : IChatThreadRepository
{
    public async Task<ChatThread?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatThreads.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(ChatThread entity, CancellationToken cancellationToken = default)
    {
        dbContext.ChatThreads.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(ChatThread entity)
    {
        dbContext.ChatThreads.Remove(entity);
    }

    public async Task<IReadOnlyList<ChatThread>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatThreads
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.UpdatedUtc)
            .ToListAsync(cancellationToken);
    }
}

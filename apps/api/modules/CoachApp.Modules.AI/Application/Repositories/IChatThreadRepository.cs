using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.AI.Application.Repositories;

public interface IChatThreadRepository : IGenericRepository<ChatThread, Guid>
{
    Task<IReadOnlyList<ChatThread>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

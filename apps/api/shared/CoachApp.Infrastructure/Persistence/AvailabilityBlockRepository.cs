using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AvailabilityBlockRepository(AppDbContext dbContext) : IAvailabilityBlockRepository
{
    public async Task<AvailabilityBlock?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.AvailabilityBlocks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(AvailabilityBlock entity, CancellationToken cancellationToken = default)
    {
        dbContext.AvailabilityBlocks.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(AvailabilityBlock entity)
    {
        dbContext.AvailabilityBlocks.Remove(entity);
    }

    public async Task<IReadOnlyList<AvailabilityBlock>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AvailabilityBlocks
            .Where(x => x.AthleteId == athleteId)
            .OrderBy(x => x.DayOfWeek)
            .ToListAsync(cancellationToken);
    }
}

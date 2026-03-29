using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AthleteEventRepository(AppDbContext dbContext) : IAthleteEventRepository
{
    public async Task<AthleteEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteEvents.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(AthleteEvent entity, CancellationToken cancellationToken = default)
    {
        dbContext.AthleteEvents.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(AthleteEvent entity)
    {
        dbContext.AthleteEvents.Remove(entity);
    }

    public async Task<IReadOnlyList<AthleteEvent>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteEvents
            .Where(x => x.AthleteId == athleteId)
            .OrderBy(x => x.EventDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AthleteEvent>> ListForAthleteInDateRangeAsync(
        string athleteId,
        DateOnly start,
        DateOnly end,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteEvents
            .Where(x => x.AthleteId == athleteId && x.EventDate >= start && x.EventDate <= end)
            .OrderBy(x => x.EventDate)
            .ToListAsync(cancellationToken);
    }
}

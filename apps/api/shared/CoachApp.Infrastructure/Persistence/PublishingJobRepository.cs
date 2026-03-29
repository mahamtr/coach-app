using CoachApp.Modules.Publishing;
using CoachApp.Modules.Publishing.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class PublishingJobRepository(AppDbContext dbContext) : IPublishingJobRepository
{
    public async Task<PublishingJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.PublishingJobs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task AddAsync(PublishingJob entity, CancellationToken cancellationToken = default)
    {
        dbContext.PublishingJobs.Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(PublishingJob entity)
    {
        dbContext.PublishingJobs.Remove(entity);
    }

    public async Task<IReadOnlyList<PublishingJob>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.PublishingJobs
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);
    }
}

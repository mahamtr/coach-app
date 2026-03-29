using CoachApp.SharedKernel;
using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Infrastructure.Persistence;

public sealed class EfRepository<TEntity, TId>(AppDbContext dbContext) : IGenericRepository<TEntity, TId>
    where TEntity : Entity
{
    public async Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<TEntity>().FindAsync([id!], cancellationToken);
    }

    public Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        dbContext.Set<TEntity>().Add(entity);
        return Task.CompletedTask;
    }

    public void Remove(TEntity entity)
    {
        dbContext.Set<TEntity>().Remove(entity);
    }
}

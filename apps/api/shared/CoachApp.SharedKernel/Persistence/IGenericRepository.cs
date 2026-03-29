namespace CoachApp.SharedKernel.Persistence;

public interface IGenericRepository<TEntity, in TId>
    where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    void Remove(TEntity entity);
}

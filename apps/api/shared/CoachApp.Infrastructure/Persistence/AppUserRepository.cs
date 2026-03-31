using CoachApp.Modules.Identity;
using CoachApp.Modules.Identity.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AppUserRepository(AppDbContext dbContext) : IAppUserRepository
{
    public Task<AppUser?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return dbContext.AppUsers.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
    }

    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return dbContext.AppUsers.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
    }

    public async Task<IReadOnlyList<AppUser>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.AppUsers.Where(x => x.IsActive).ToListAsync(cancellationToken);
    }

    public Task AddAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        dbContext.AppUsers.Add(user);
        return Task.CompletedTask;
    }
}

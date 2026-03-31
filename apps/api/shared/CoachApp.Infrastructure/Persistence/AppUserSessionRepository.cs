using CoachApp.Modules.Identity;
using CoachApp.Modules.Identity.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AppUserSessionRepository(AppDbContext dbContext) : IAppUserSessionRepository
{
    public Task<AppUserSession?> GetActiveByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return dbContext.AppUserSessions.FirstOrDefaultAsync(
            x => x.TokenHash == tokenHash && !x.IsRevoked && x.ExpiresUtc > now,
            cancellationToken);
    }

    public Task AddAsync(AppUserSession session, CancellationToken cancellationToken = default)
    {
        dbContext.AppUserSessions.Add(session);
        return Task.CompletedTask;
    }
}

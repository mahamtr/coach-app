namespace CoachApp.Modules.Identity.Application.Repositories;

public interface IAppUserSessionRepository
{
    Task<AppUserSession?> GetActiveByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task AddAsync(AppUserSession session, CancellationToken cancellationToken = default);
}

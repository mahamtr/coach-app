namespace CoachApp.Modules.Identity.Application.Services;

public interface ICurrentUserContext
{
    Task<CurrentUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}

public sealed record CurrentUser(
    Guid UserId,
    string Email,
    string AuthProvider,
    string AthleteId,
    bool IsActive);

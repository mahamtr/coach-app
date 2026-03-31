namespace CoachApp.Modules.Identity.Application.Services;

public interface IUserAthleteResolver
{
    Task<string?> GetAthleteIdAsync(Guid userId, CancellationToken cancellationToken = default);
}

namespace CoachApp.Modules.Identity.Application.Repositories;

public interface IAthleteProfileRepository
{
    Task<AthleteProfile> GetByAthleteIdAsync(string athleteId, CancellationToken cancellationToken = default);
}

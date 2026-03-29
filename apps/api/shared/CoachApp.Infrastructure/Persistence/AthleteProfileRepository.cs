using CoachApp.Modules.Identity;
using CoachApp.Modules.Identity.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AthleteProfileRepository(AppDbContext dbContext) : IAthleteProfileRepository
{
    public async Task<AthleteProfile> GetByAthleteIdAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteProfiles.FirstAsync(x => x.AthleteId == athleteId, cancellationToken);
    }
}

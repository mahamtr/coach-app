using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class ConstraintNoteRepository(AppDbContext dbContext) : IConstraintNoteRepository
{
    public async Task<IReadOnlyList<ConstraintNote>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default)
    {
        return await dbContext.ConstraintNotes
            .Where(x => x.AthleteId == athleteId)
            .OrderByDescending(x => x.Severity)
            .ToListAsync(cancellationToken);
    }
}

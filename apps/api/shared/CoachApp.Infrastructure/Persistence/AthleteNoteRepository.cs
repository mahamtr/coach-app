using CoachApp.Modules.Activities;
using CoachApp.Modules.Activities.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure.Persistence;

public sealed class AthleteNoteRepository(AppDbContext dbContext) : IAthleteNoteRepository
{
    public async Task<IReadOnlyList<AthleteNote>> ListForParentAsync(
        string parentType,
        string parentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.AthleteNotes
            .Where(x => x.ParentType == parentType && x.ParentId == parentId)
            .ToListAsync(cancellationToken);
    }
}

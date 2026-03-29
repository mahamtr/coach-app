namespace CoachApp.Modules.Activities.Application.Repositories;

public interface IAthleteNoteRepository
{
    Task<IReadOnlyList<AthleteNote>> ListForParentAsync(
        string parentType,
        string parentId,
        CancellationToken cancellationToken = default);
}

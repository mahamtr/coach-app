namespace CoachApp.Modules.Planning.Application.Repositories;

public interface IConstraintNoteRepository
{
    Task<IReadOnlyList<ConstraintNote>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

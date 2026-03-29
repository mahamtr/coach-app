using CoachApp.SharedKernel.Persistence;

namespace CoachApp.Modules.Publishing.Application.Repositories;

public interface IPublishingJobRepository : IGenericRepository<PublishingJob, Guid>
{
    Task<IReadOnlyList<PublishingJob>> ListForAthleteAsync(string athleteId, CancellationToken cancellationToken = default);
}

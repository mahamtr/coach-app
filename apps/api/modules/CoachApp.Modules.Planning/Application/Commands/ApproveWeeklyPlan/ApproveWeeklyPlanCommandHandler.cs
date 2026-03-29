using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.Modules.Publishing;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;

public sealed class ApproveWeeklyPlanCommandHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IGenericRepository<PublishingJob, Guid> publishingJobRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<ApproveWeeklyPlanCommand, ApproveWeeklyPlanResult>
{
    public async Task<ApproveWeeklyPlanResult> Handle(ApproveWeeklyPlanCommand request, CancellationToken cancellationToken)
    {
        var current = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        current.IsApproved = true;
        current.Status = "Approved";
        current.UpdatedUtc = DateTimeOffset.UtcNow;

        await publishingJobRepository.AddAsync(new PublishingJob
        {
            AthleteId = request.AthleteId,
            TargetConnector = "Garmin",
            ArtifactType = "Plan",
            TargetId = current.Id.ToString(),
            Status = "Queued",
            AttemptCount = 0,
            LastMessage = "Approved plan queued for simulated Garmin publishing."
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ApproveWeeklyPlanResult(current.Id, current.Status, current.IsApproved);
    }
}

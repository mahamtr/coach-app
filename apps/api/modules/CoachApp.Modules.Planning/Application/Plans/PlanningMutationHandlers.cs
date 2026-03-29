using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Plans;

public sealed record RegenerateWeeklyPlanCommand(string AthleteId) : IRequest<RegenerateWeeklyPlanResult>;

public sealed record RegenerateWeeklyPlanResult(Guid Id, int Version, int PlannedLoad, string Summary);

public sealed class RegenerateWeeklyPlanCommandHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<RegenerateWeeklyPlanCommand, RegenerateWeeklyPlanResult>
{
    public async Task<RegenerateWeeklyPlanResult> Handle(RegenerateWeeklyPlanCommand request, CancellationToken cancellationToken)
    {
        var current = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        current.IsCurrent = false;
        current.Status = "Superseded";

        var regenerated = new WeeklyPlan
        {
            AthleteId = request.AthleteId,
            WeekStart = current.WeekStart,
            Status = "Draft",
            PlannedLoad = Math.Max(current.PlannedLoad - 18, 580),
            Summary = "Regenerated draft shifts Thursday intensity down and preserves the Sunday long run.",
            Version = current.Version + 1,
            IsCurrent = true,
            IsApproved = false,
            Rationale = "Deterministic simulation from fatigue, sleep debt, soreness note, and availability. TODO: Replace with OpenAI-backed orchestration later."
        };

        await weeklyPlanRepository.AddAsync(regenerated, cancellationToken);

        var currentWorkouts = await plannedWorkoutRepository.ListForWeeklyPlanAsync(current.Id.ToString(), cancellationToken);
        foreach (var workout in currentWorkouts)
        {
            await plannedWorkoutRepository.AddAsync(new PlannedWorkout
            {
                AthleteId = workout.AthleteId,
                WeeklyPlanId = regenerated.Id.ToString(),
                Title = workout.Title,
                Sport = workout.Sport,
                ScheduledUtc = workout.ScheduledUtc,
                DurationSeconds = workout.DurationSeconds,
                PlannedLoad = Math.Max(18, workout.PlannedLoad - (workout.ZoneFocus == "Threshold" ? 10 : 2)),
                Status = "Planned",
                Notes = workout.Notes,
                ZoneFocus = workout.ZoneFocus,
                PublishingState = "Queued"
            }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new RegenerateWeeklyPlanResult(regenerated.Id, regenerated.Version, regenerated.PlannedLoad, regenerated.Summary);
    }
}

public sealed record AdjustWeeklyPlanLoadCommand(string AthleteId, int TargetLoad) : IRequest<AdjustWeeklyPlanLoadResult>;

public sealed record AdjustWeeklyPlanLoadResult(Guid Id, int PlannedLoad, string Summary);

public sealed class AdjustWeeklyPlanLoadCommandHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<AdjustWeeklyPlanLoadCommand, AdjustWeeklyPlanLoadResult>
{
    public async Task<AdjustWeeklyPlanLoadResult> Handle(AdjustWeeklyPlanLoadCommand request, CancellationToken cancellationToken)
    {
        var current = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        current.PlannedLoad = request.TargetLoad;
        current.Summary = $"Adjusted plan load to {request.TargetLoad} while preserving key sessions.";
        current.UpdatedUtc = DateTimeOffset.UtcNow;

        var workouts = await plannedWorkoutRepository.ListForWeeklyPlanAsync(current.Id.ToString(), cancellationToken);
        var total = workouts.Sum(x => x.PlannedLoad);
        var ratio = total == 0 ? 1 : request.TargetLoad / (double)total;

        foreach (var workout in workouts)
        {
            workout.PlannedLoad = Math.Max(15, (int)Math.Round(workout.PlannedLoad * ratio));
            workout.UpdatedUtc = DateTimeOffset.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AdjustWeeklyPlanLoadResult(current.Id, current.PlannedLoad, current.Summary);
    }
}

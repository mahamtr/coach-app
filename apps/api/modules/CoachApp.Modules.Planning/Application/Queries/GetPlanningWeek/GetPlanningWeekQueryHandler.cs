using CoachApp.Modules.Planning.Application.Repositories;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;

public sealed class GetPlanningWeekQueryHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository) : IRequestHandler<GetPlanningWeekQuery, PlanningWeekResult>
{
    public async Task<PlanningWeekResult> Handle(GetPlanningWeekQuery request, CancellationToken cancellationToken)
    {
        var plans = await weeklyPlanRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var current = plans.First(x => x.IsCurrent);
        var workouts = await plannedWorkoutRepository.ListForWeeklyPlanAsync(current.Id.ToString(), cancellationToken);

        return new PlanningWeekResult(
            new PlanningWeekCurrentPlanResult(
                current.Id,
                current.WeekStart.ToString("yyyy-MM-dd"),
                current.Status,
                current.Summary,
                current.PlannedLoad,
                current.Version,
                current.IsApproved,
                current.Rationale),
            plans.Select(x => new PlanningWeekPlanVersionResult(
                x.Id,
                x.WeekStart.ToString("yyyy-MM-dd"),
                x.Status,
                x.Summary,
                x.PlannedLoad,
                x.Version,
                x.IsCurrent,
                x.IsApproved))
            .ToList(),
            workouts.Select(x => new PlanningWeekWorkoutResult(
                x.Id,
                x.Title,
                x.Sport,
                x.ScheduledUtc,
                x.PlannedLoad,
                x.Status,
                x.PublishingState))
            .ToList());
    }
}

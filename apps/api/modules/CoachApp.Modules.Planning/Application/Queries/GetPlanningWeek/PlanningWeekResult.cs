namespace CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;

public sealed record PlanningWeekResult(
    PlanningWeekCurrentPlanResult Current,
    IReadOnlyList<PlanningWeekPlanVersionResult> Versions,
    IReadOnlyList<PlanningWeekWorkoutResult> Workouts);

public sealed record PlanningWeekCurrentPlanResult(
    Guid Id,
    string WeekStart,
    string Status,
    string Summary,
    int PlannedLoad,
    int Version,
    bool IsApproved,
    string Rationale);

public sealed record PlanningWeekPlanVersionResult(
    Guid Id,
    string WeekStart,
    string Status,
    string Summary,
    int PlannedLoad,
    int Version,
    bool IsCurrent,
    bool IsApproved);

public sealed record PlanningWeekWorkoutResult(
    Guid Id,
    string Title,
    string Sport,
    DateTimeOffset ScheduledUtc,
    int PlannedLoad,
    string Status,
    string PublishingState);

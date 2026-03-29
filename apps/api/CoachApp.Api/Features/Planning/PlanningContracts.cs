namespace CoachApp.Api.Features.Planning;

public sealed record PlanningWeekResponse(
    PlanningWeekCurrentContract Current,
    IReadOnlyList<PlanningWeekVersionContract> Versions,
    IReadOnlyList<PlanningWeekWorkoutContract> Workouts);

public sealed record PlanningWeekCurrentContract(
    Guid Id,
    string WeekStart,
    string Status,
    string Summary,
    int PlannedLoad,
    int Version,
    bool IsApproved,
    string Rationale);

public sealed record PlanningWeekVersionContract(
    Guid Id,
    string WeekStart,
    string Status,
    string Summary,
    int PlannedLoad,
    int Version,
    bool IsCurrent,
    bool IsApproved);

public sealed record PlanningWeekWorkoutContract(
    Guid Id,
    string Title,
    string Sport,
    DateTimeOffset ScheduledUtc,
    int PlannedLoad,
    string Status,
    string PublishingState);

public sealed record ApproveWeeklyPlanResponse(Guid Id, string Status, bool IsApproved);

using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class PlannedWorkout : Entity
{
    public required string AthleteId { get; set; }
    public required string WeeklyPlanId { get; set; }
    public required string Title { get; set; }
    public required string Sport { get; set; }
    public DateTimeOffset ScheduledUtc { get; set; }
    public int DurationSeconds { get; set; }
    public int PlannedLoad { get; set; }
    public string Status { get; set; } = "Planned";
    public string Notes { get; set; } = string.Empty;
    public string ZoneFocus { get; set; } = string.Empty;
    public string PublishingState { get; set; } = "Queued";
}

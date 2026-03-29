using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class AthleteGoal : Entity
{
    public required string AthleteId { get; set; }
    public required string Title { get; set; }
    public required string GoalType { get; set; }
    public string Status { get; set; } = "Active";
    public string Summary { get; set; } = string.Empty;
}

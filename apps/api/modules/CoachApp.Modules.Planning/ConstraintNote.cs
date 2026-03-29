using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class ConstraintNote : Entity
{
    public required string AthleteId { get; set; }
    public required string Category { get; set; }
    public required string Content { get; set; }
    public string Severity { get; set; } = "Medium";
}

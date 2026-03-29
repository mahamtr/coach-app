using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class WeeklyPlan : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly WeekStart { get; set; }
    public string Status { get; set; } = "Draft";
    public string Summary { get; set; } = string.Empty;
    public int PlannedLoad { get; set; }
    public int Version { get; set; } = 1;
    public bool IsCurrent { get; set; } = true;
    public bool IsApproved { get; set; }
    public string Rationale { get; set; } = string.Empty;
    public DataProvenanceKind Provenance { get; set; } = DataProvenanceKind.AppDerived;
}

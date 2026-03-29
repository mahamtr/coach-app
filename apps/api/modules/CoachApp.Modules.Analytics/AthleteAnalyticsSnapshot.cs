using CoachApp.SharedKernel;

namespace CoachApp.Modules.Analytics;

public sealed class AthleteAnalyticsSnapshot : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public int PlannedLoad { get; set; }
    public int CompletedLoad { get; set; }
    public int Fitness { get; set; }
    public int Fatigue { get; set; }
    public int Form { get; set; }
    public int Readiness { get; set; }
    public decimal CompliancePercent { get; set; }
    public DataProvenanceKind Provenance { get; set; } = DataProvenanceKind.AppDerived;
}

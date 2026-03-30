using CoachApp.SharedKernel;

namespace CoachApp.Modules.Wellness;

public sealed class ImportedStressSummary : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public int StressScore { get; set; }
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

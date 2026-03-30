using CoachApp.SharedKernel;

namespace CoachApp.Modules.Wellness;

public sealed class ImportedRestingHeartRateSummary : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public int RestingHeartRate { get; set; }
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

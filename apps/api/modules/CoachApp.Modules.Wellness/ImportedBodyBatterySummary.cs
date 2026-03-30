using CoachApp.SharedKernel;

namespace CoachApp.Modules.Wellness;

public sealed class ImportedBodyBatterySummary : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public int BodyBattery { get; set; }
    public int MinBodyBattery { get; set; }
    public int MaxBodyBattery { get; set; }
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

using CoachApp.SharedKernel;

namespace CoachApp.Modules.Wellness;

public sealed class ImportedWellnessSummary : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public int SleepSeconds { get; set; }
    public int RestingHeartRate { get; set; }
    public int StressScore { get; set; }
    public int BodyBattery { get; set; }
    public int ReadinessNoteScore { get; set; }
    public DataProvenanceKind Provenance { get; set; } = DataProvenanceKind.Imported;
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

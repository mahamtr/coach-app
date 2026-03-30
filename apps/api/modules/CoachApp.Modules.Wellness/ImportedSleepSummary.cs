using CoachApp.SharedKernel;

namespace CoachApp.Modules.Wellness;

public sealed class ImportedSleepSummary : Entity
{
    public required string AthleteId { get; set; }
    public DateOnly Day { get; set; }
    public DateTimeOffset? SleepStartUtc { get; set; }
    public DateTimeOffset? SleepEndUtc { get; set; }
    public int SleepSeconds { get; set; }
    public int DeepSleepSeconds { get; set; }
    public int LightSleepSeconds { get; set; }
    public int RemSleepSeconds { get; set; }
    public int AwakeSeconds { get; set; }
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

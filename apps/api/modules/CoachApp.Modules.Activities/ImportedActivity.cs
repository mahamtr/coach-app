using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class ImportedActivity : Entity
{
    public required string ExternalId { get; set; }
    public required string AthleteId { get; set; }
    public required string Sport { get; set; }
    public string ActivityType { get; set; } = string.Empty;
    public required string Title { get; set; }
    public DateTimeOffset StartedUtc { get; set; }
    public DateTimeOffset? StartedLocal { get; set; }
    public string TimeZone { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public int? MovingDurationSeconds { get; set; }
    public decimal DistanceMeters { get; set; }
    public int Calories { get; set; }
    public decimal? TrainingStressScore { get; set; }
    public decimal? AverageHeartRate { get; set; }
    public decimal? MaxHeartRate { get; set; }
    public decimal? AveragePowerWatts { get; set; }
    public decimal? MaxPowerWatts { get; set; }
    public decimal? AveragePaceSecondsPerKilometer { get; set; }
    public decimal? AverageSpeedMetersPerSecond { get; set; }
    public int? AverageCadence { get; set; }
    public int ElevationGainMeters { get; set; }
    public string WeatherSummary { get; set; } = string.Empty;
    public string ComplianceSummary { get; set; } = string.Empty;
    public string? PlannedWorkoutId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public DataProvenanceKind Provenance { get; set; } = DataProvenanceKind.Imported;
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
    public string? RawFileKey { get; set; }
}

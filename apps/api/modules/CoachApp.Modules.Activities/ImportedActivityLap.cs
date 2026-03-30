using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class ImportedActivityLap : Entity
{
    public required Guid ImportedActivityId { get; set; }
    public int LapIndex { get; set; }
    public int DurationSeconds { get; set; }
    public decimal DistanceMeters { get; set; }
    public decimal? AverageHeartRate { get; set; }
    public decimal? AveragePowerWatts { get; set; }
    public int? AverageCadence { get; set; }
    public int ElevationGainMeters { get; set; }
}

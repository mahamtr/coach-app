using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class ImportedActivitySplit : Entity
{
    public required Guid ImportedActivityId { get; set; }
    public int SplitIndex { get; set; }
    public string SplitType { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public decimal DistanceMeters { get; set; }
    public decimal? AverageHeartRate { get; set; }
    public decimal? AveragePowerWatts { get; set; }
}

namespace CoachApp.Infrastructure;

public sealed class GarminOptions
{
    public const string SectionName = "Garmin";
    public string Domain { get; set; } = "garmin.com";
    public string ChinaDomain { get; set; } = "garmin.cn";
    public int BackfillDays { get; set; } = 365;
    public int IncrementalActivityLookbackDays { get; set; } = 14;
    public int IncrementalWellnessLookbackDays { get; set; } = 14;
    public string RawFilesRoot { get; set; } = "garmin-raw";
    public int TimeoutSeconds { get; set; } = 30;
}

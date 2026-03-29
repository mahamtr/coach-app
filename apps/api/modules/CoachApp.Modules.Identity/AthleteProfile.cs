using CoachApp.SharedKernel;

namespace CoachApp.Modules.Identity;

public sealed class AthleteProfile : Entity
{
    public required string AthleteId { get; set; }
    public required string DisplayName { get; set; }
    public required string PrimarySport { get; set; }
    public string Goal { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public string Units { get; set; } = "Metric";
    public string TimeZone { get; set; } = "Europe/Berlin";
    public bool GarminConnected { get; set; }
}

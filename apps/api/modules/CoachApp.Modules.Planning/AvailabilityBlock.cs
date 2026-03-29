using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class AvailabilityBlock : Entity
{
    public required string AthleteId { get; set; }
    public required string DayOfWeek { get; set; }
    public required string WindowLabel { get; set; }
    public int AvailableMinutes { get; set; }
}

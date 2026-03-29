using CoachApp.SharedKernel;

namespace CoachApp.Modules.Planning;

public sealed class AthleteEvent : Entity
{
    public required string AthleteId { get; set; }
    public required string Title { get; set; }
    public required string EventType { get; set; }
    public DateOnly EventDate { get; set; }
    public string Priority { get; set; } = "A";
    public string Location { get; set; } = string.Empty;
}

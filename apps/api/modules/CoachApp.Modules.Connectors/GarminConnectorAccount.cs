using CoachApp.SharedKernel;

namespace CoachApp.Modules.Connectors;

public sealed class GarminConnectorAccount : Entity
{
    public required string ExternalAthleteId { get; set; }
    public string Status { get; set; } = "Connected";
    public DateTimeOffset LastSuccessfulSyncUtc { get; set; }
    public string CapabilitySummary { get; set; } = "activities, wellness, workouts, plans";
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

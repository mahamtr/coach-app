using CoachApp.SharedKernel;

namespace CoachApp.Modules.Publishing;

public sealed class PublishingJob : Entity
{
    public required string AthleteId { get; set; }
    public required string TargetConnector { get; set; }
    public required string ArtifactType { get; set; }
    public string Status { get; set; } = "Queued";
    public string TargetId { get; set; } = string.Empty;
    public string ExternalArtifactId { get; set; } = string.Empty;
    public string ExternalScheduleId { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public DateTimeOffset? LastAttemptUtc { get; set; }
    public string LastMessage { get; set; } = string.Empty;
    public string LastFailureCode { get; set; } = string.Empty;
    public string LastFailureMessage { get; set; } = string.Empty;
}

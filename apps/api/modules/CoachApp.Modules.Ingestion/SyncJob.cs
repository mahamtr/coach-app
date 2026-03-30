using CoachApp.SharedKernel;

namespace CoachApp.Modules.Ingestion;

public sealed class SyncJob : Entity
{
    public required string AthleteId { get; set; }
    public required string ConnectorName { get; set; }
    public required string SyncType { get; set; }
    public string Domain { get; set; } = string.Empty;
    public DateTimeOffset? WindowStartUtc { get; set; }
    public DateTimeOffset? WindowEndUtc { get; set; }
    public string Cursor { get; set; } = string.Empty;
    public string Status { get; set; } = "Queued";
    public int AttemptCount { get; set; }
    public string LastError { get; set; } = string.Empty;
    public DateTimeOffset? StartedUtc { get; set; }
    public DateTimeOffset? CompletedUtc { get; set; }
}

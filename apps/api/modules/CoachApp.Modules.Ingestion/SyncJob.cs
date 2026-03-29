using CoachApp.SharedKernel;

namespace CoachApp.Modules.Ingestion;

public sealed class SyncJob : Entity
{
    public required string ConnectorName { get; set; }
    public required string SyncType { get; set; }
    public string Status { get; set; } = "Queued";
}

using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class ImportedActivityFile : Entity
{
    public required Guid ImportedActivityId { get; set; }
    public required string FileType { get; set; }
    public required string BlobKey { get; set; }
    public string ContentType { get; set; } = "application/octet-stream";
    public string Checksum { get; set; } = string.Empty;
    public bool IsPrimary { get; set; } = true;
    public DateTimeOffset DownloadedUtc { get; set; } = DateTimeOffset.UtcNow;
}

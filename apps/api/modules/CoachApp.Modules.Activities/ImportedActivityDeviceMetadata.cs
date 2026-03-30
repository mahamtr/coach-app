using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class ImportedActivityDeviceMetadata : Entity
{
    public required Guid ImportedActivityId { get; set; }
    public string Manufacturer { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public string SoftwareVersion { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
}

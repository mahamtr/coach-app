namespace CoachApp.Infrastructure;

public sealed class GarminOptions
{
    public const string SectionName = "Garmin";
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
}

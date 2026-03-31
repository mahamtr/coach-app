using CoachApp.SharedKernel;

namespace CoachApp.Modules.Connectors;

public sealed class GarminConnectorAccount : Entity
{
    public Guid UserId { get; set; }
    public string AthleteId { get; set; } = string.Empty;
    public required string ExternalAthleteId { get; set; }
    public required string Email { get; set; }
    public string Domain { get; set; } = "garmin.com";
    public bool IsChinaAccount { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string MeasurementSystem { get; set; } = string.Empty;
    public string Status { get; set; } = "Connected";
    public string AuthState { get; set; } = "Disconnected";
    public bool IsConnected { get; set; }
    public bool IsPaused { get; set; }
    public string CapabilitySummary { get; set; } = "activities, wellness, workouts, plans";
    public DateTimeOffset? LastSuccessfulSyncUtc { get; set; }
    public DateTimeOffset? LastAttemptedSyncUtc { get; set; }
    public DateTimeOffset? PausedUtc { get; set; }
    public string LastFailureCode { get; set; } = string.Empty;
    public string LastFailureMessage { get; set; } = string.Empty;
    public string MfaMethod { get; set; } = string.Empty;
    public string PendingMfaStateJson { get; set; } = string.Empty;
    public string OAuthConsumerKey { get; set; } = string.Empty;
    public string OAuthConsumerSecret { get; set; } = string.Empty;
    public string OAuth1Token { get; set; } = string.Empty;
    public string OAuth1TokenSecret { get; set; } = string.Empty;
    public string MfaToken { get; set; } = string.Empty;
    public string OAuth2AccessToken { get; set; } = string.Empty;
    public string OAuth2RefreshToken { get; set; } = string.Empty;
    public string OAuth2TokenType { get; set; } = "Bearer";
    public DateTimeOffset? OAuth2AccessTokenExpiresUtc { get; set; }
    public DateTimeOffset? OAuth2RefreshTokenExpiresUtc { get; set; }
    public SourceSystemKind SourceSystem { get; set; } = SourceSystemKind.Garmin;
}

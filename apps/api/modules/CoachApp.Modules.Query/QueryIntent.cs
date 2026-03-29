namespace CoachApp.Modules.Query;

public sealed record QueryIntent(
    string IntentName,
    string MetricName,
    DateOnly FromDay,
    DateOnly ToDay,
    string AthleteId);

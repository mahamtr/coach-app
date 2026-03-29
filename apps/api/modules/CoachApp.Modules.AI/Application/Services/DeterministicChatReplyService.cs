using CoachApp.Modules.Analytics;

namespace CoachApp.Modules.AI.Application.Services;

public sealed class DeterministicChatReplyService
{
    public string Build(string prompt, AthleteAnalyticsSnapshot analytics)
    {
        var normalized = prompt.Trim().ToLowerInvariant();

        if (normalized.Contains("form") || normalized.Contains("fatigue"))
        {
            return $"Form is {analytics.Form} because fatigue ({analytics.Fatigue}) is outpacing fitness ({analytics.Fitness}) during this build week.";
        }

        if (normalized.Contains("sleep") || normalized.Contains("readiness"))
        {
            return $"Readiness is {analytics.Readiness} today. The deterministic summary flags sleep debt as the main limiter rather than under-training.";
        }

        return $"Recent planned load is {analytics.PlannedLoad} and completed load is {analytics.CompletedLoad}. This answer is generated deterministically from seeded athlete history.";
    }
}

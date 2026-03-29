namespace CoachApp.Modules.AI;

public sealed record PlannerContext(
    string AthleteId,
    int Fitness,
    int Fatigue,
    int Readiness,
    int PlannedLoad,
    string NotesSummary);

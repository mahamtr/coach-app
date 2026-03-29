namespace CoachApp.Infrastructure;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";
    public bool Enabled { get; set; } = true;
    public bool ResetDatabaseOnStartup { get; set; } = true;
}

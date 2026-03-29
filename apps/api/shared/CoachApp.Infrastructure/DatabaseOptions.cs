namespace CoachApp.Infrastructure;

public sealed class DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";
    public string Postgres { get; set; } = "Host=localhost;Port=5432;Database=coachapp;Username=coachapp;Password=coachapp";
}

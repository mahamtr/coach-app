using CoachApp.Modules.AI;
using CoachApp.Modules.Activities;
using CoachApp.Modules.Analytics;
using CoachApp.Modules.Connectors;
using CoachApp.Modules.Identity;
using CoachApp.Modules.Planning;
using CoachApp.Modules.Publishing;
using CoachApp.Modules.Wellness;
using Microsoft.EntityFrameworkCore;

namespace CoachApp.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AthleteProfile> AthleteProfiles => Set<AthleteProfile>();
    public DbSet<ImportedActivity> Activities => Set<ImportedActivity>();
    public DbSet<AthleteNote> AthleteNotes => Set<AthleteNote>();
    public DbSet<ImportedWellnessSummary> WellnessSummaries => Set<ImportedWellnessSummary>();
    public DbSet<AthleteAnalyticsSnapshot> AnalyticsSnapshots => Set<AthleteAnalyticsSnapshot>();
    public DbSet<GarminConnectorAccount> GarminConnectorAccounts => Set<GarminConnectorAccount>();
    public DbSet<WeeklyPlan> WeeklyPlans => Set<WeeklyPlan>();
    public DbSet<PlannedWorkout> PlannedWorkouts => Set<PlannedWorkout>();
    public DbSet<AthleteGoal> AthleteGoals => Set<AthleteGoal>();
    public DbSet<AthleteEvent> AthleteEvents => Set<AthleteEvent>();
    public DbSet<AvailabilityBlock> AvailabilityBlocks => Set<AvailabilityBlock>();
    public DbSet<ConstraintNote> ConstraintNotes => Set<ConstraintNote>();
    public DbSet<ChatThread> ChatThreads => Set<ChatThread>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<PublishingJob> PublishingJobs => Set<PublishingJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AthleteProfile>().HasIndex(x => x.AthleteId).IsUnique();
        modelBuilder.Entity<ImportedActivity>().HasIndex(x => new { x.AthleteId, x.StartedUtc });
        modelBuilder.Entity<AthleteNote>().HasIndex(x => new { x.ParentType, x.ParentId });
        modelBuilder.Entity<ImportedWellnessSummary>().HasIndex(x => new { x.AthleteId, x.Day });
        modelBuilder.Entity<AthleteAnalyticsSnapshot>().HasIndex(x => new { x.AthleteId, x.Day });
        modelBuilder.Entity<WeeklyPlan>().HasIndex(x => new { x.AthleteId, x.WeekStart });
        modelBuilder.Entity<PlannedWorkout>().HasIndex(x => new { x.AthleteId, x.ScheduledUtc });
        modelBuilder.Entity<AthleteGoal>().HasIndex(x => x.AthleteId);
        modelBuilder.Entity<AthleteEvent>().HasIndex(x => new { x.AthleteId, x.EventDate });
        modelBuilder.Entity<AvailabilityBlock>().HasIndex(x => x.AthleteId);
        modelBuilder.Entity<ConstraintNote>().HasIndex(x => x.AthleteId);
        modelBuilder.Entity<ChatThread>().HasIndex(x => x.AthleteId);
        modelBuilder.Entity<ChatMessage>().HasIndex(x => x.ChatThreadId);
        modelBuilder.Entity<PublishingJob>().HasIndex(x => new { x.AthleteId, x.TargetId });
        modelBuilder.Entity<GarminConnectorAccount>().HasIndex(x => x.ExternalAthleteId);
    }
}

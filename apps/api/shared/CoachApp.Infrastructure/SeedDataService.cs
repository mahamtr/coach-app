using CoachApp.Modules.AI;
using CoachApp.Modules.Activities;
using CoachApp.Modules.Analytics;
using CoachApp.Modules.Connectors;
using CoachApp.Modules.Identity;
using CoachApp.Modules.Planning;
using CoachApp.Modules.Publishing;
using CoachApp.Modules.Wellness;
using CoachApp.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoachApp.Infrastructure;

public sealed class SeedDataService(
    AppDbContext dbContext,
    IOptions<SeedOptions> seedOptions)
{
    public async Task EnsureDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if (seedOptions.Value.ResetDatabaseOnStartup)
        {
            await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        }

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDatabaseAsync(cancellationToken);

        if (!seedOptions.Value.Enabled)
        {
            if (!await dbContext.AthleteProfiles.AnyAsync(cancellationToken))
            {
                SeedBootstrapData();
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        if (await dbContext.AthleteProfiles.AnyAsync(cancellationToken))
        {
            return;
        }

        const string athleteId = "athlete-demo";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var monday = StartOfWeek(today);

        var profile = new AthleteProfile
        {
            AthleteId = athleteId,
            DisplayName = "Alex Thompson",
            PrimarySport = "Triathlon",
            Goal = "Build toward Berlin 70.3 with durable bike strength and improved run resilience.",
            Location = "Berlin, Germany",
            Bio = "Serious endurance athlete balancing work travel with a 70.3 build.",
            Units = "Metric",
            TimeZone = "Europe/Berlin",
            GarminConnected = true
        };
        dbContext.AthleteProfiles.Add(profile);

        dbContext.GarminConnectorAccounts.Add(new GarminConnectorAccount
        {
            AthleteId = athleteId,
            ExternalAthleteId = athleteId,
            Email = "alex@example.com",
            Status = "Connected",
            AuthState = "Authenticated",
            IsConnected = true,
            LastSuccessfulSyncUtc = DateTimeOffset.UtcNow.AddMinutes(-18),
            LastAttemptedSyncUtc = DateTimeOffset.UtcNow.AddMinutes(-18),
            CapabilitySummary = "activities, wellness, workouts, plans"
        });

        dbContext.AthleteGoals.AddRange(
            new AthleteGoal
            {
                AthleteId = athleteId,
                Title = "Berlin 70.3 Build",
                GoalType = "Race",
                Status = "Active",
                Summary = "Raise sustainable bike load without compromising long-run consistency."
            },
            new AthleteGoal
            {
                AthleteId = athleteId,
                Title = "Sleep Stability",
                GoalType = "Recovery",
                Status = "Active",
                Summary = "Hold average sleep above 7h during the current training block."
            });

        dbContext.AthleteEvents.AddRange(
            new AthleteEvent
            {
                AthleteId = athleteId,
                Title = "Berlin 70.3",
                EventType = "Race",
                EventDate = today.AddDays(112),
                Priority = "A",
                Location = "Berlin"
            },
            new AthleteEvent
            {
                AthleteId = athleteId,
                Title = "Club Time Trial",
                EventType = "Tune-Up",
                EventDate = today.AddDays(18),
                Priority = "B",
                Location = "Potsdam"
            });

        dbContext.AvailabilityBlocks.AddRange(
            CreateAvailability(athleteId, "Monday", "06:00-07:15", 75),
            CreateAvailability(athleteId, "Tuesday", "06:00-08:00", 120),
            CreateAvailability(athleteId, "Wednesday", "18:00-19:30", 90),
            CreateAvailability(athleteId, "Thursday", "06:00-07:45", 105),
            CreateAvailability(athleteId, "Friday", "12:00-13:00", 60),
            CreateAvailability(athleteId, "Saturday", "08:00-12:00", 240),
            CreateAvailability(athleteId, "Sunday", "08:00-11:30", 210));

        dbContext.ConstraintNotes.AddRange(
            new ConstraintNote
            {
                AthleteId = athleteId,
                Category = "Travel",
                Content = "Thursday evening travel to Munich. Prefer morning training.",
                Severity = "High"
            },
            new ConstraintNote
            {
                AthleteId = athleteId,
                Category = "Recovery",
                Content = "Lower sleep debt before the weekend key sessions.",
                Severity = "Medium"
            },
            new ConstraintNote
            {
                AthleteId = athleteId,
                Category = "Equipment",
                Content = "Trainer available weekdays, open-water swim only on weekends.",
                Severity = "Low"
            });

        for (var i = 0; i < 14; i++)
        {
            dbContext.WellnessSummaries.Add(new ImportedWellnessSummary
            {
                AthleteId = athleteId,
                Day = today.AddDays(-i),
                SleepSeconds = (7 * 3600) - (i % 4 * 600),
                RestingHeartRate = 47 + (i % 3),
                StressScore = 19 + i % 6,
                BodyBattery = 76 - i % 8,
                ReadinessNoteScore = 82 - i,
                Provenance = DataProvenanceKind.Imported,
                SourceSystem = SourceSystemKind.Garmin
            });

            dbContext.AnalyticsSnapshots.Add(new AthleteAnalyticsSnapshot
            {
                AthleteId = athleteId,
                Day = today.AddDays(-i),
                PlannedLoad = 620 + (i * 4),
                CompletedLoad = 598 + (i * 6),
                Fitness = 84 - i,
                Fatigue = 97 - i,
                Form = -13 + i,
                Readiness = 71 - i,
                CompliancePercent = 92 - i
            });
        }

        var currentPlan = new WeeklyPlan
        {
            AthleteId = athleteId,
            WeekStart = monday,
            Status = "Draft",
            PlannedLoad = 642,
            Summary = "Bike volume up 6%, Friday recovery protected, long run kept on Sunday.",
            Version = 2,
            IsCurrent = true,
            IsApproved = false,
            Rationale = "Built from load, sleep debt, soreness notes, and calendar availability."
        };
        var previousPlan = new WeeklyPlan
        {
            AthleteId = athleteId,
            WeekStart = monday,
            Status = "Superseded",
            PlannedLoad = 668,
            Summary = "Earlier draft carried more Thursday intensity before travel feedback landed.",
            Version = 1,
            IsCurrent = false,
            IsApproved = false,
            Rationale = "Earlier draft before fatigue and travel adjustments."
        };
        dbContext.WeeklyPlans.AddRange(currentPlan, previousPlan);

        var workouts = BuildPlannedWorkouts(athleteId, currentPlan.Id, monday);
        dbContext.PlannedWorkouts.AddRange(workouts);

        var activities = BuildActivities(athleteId, workouts, monday);
        dbContext.Activities.AddRange(activities);
        dbContext.ActivityFiles.AddRange(
            activities.Where(x => !string.IsNullOrWhiteSpace(x.RawFileKey)).Select(x => new ImportedActivityFile
            {
                ImportedActivityId = x.Id,
                FileType = "fit",
                BlobKey = x.RawFileKey!,
                Checksum = "seed",
                IsPrimary = true
            }));

        dbContext.AthleteNotes.AddRange(
            new AthleteNote
            {
                AthleteId = athleteId,
                ParentType = "Workout",
                ParentId = workouts[1].Id.ToString(),
                Content = "Threshold set felt controlled; can progress next week if sleep rebounds.",
                Provenance = DataProvenanceKind.AppDerived
            },
            new AthleteNote
            {
                AthleteId = athleteId,
                ParentType = "Activity",
                ParentId = activities[0].Id.ToString(),
                Content = "Bike fatigue present late in the ride, but cadence stability improved.",
                Provenance = DataProvenanceKind.Imported
            });

        var thread = new ChatThread
        {
            AthleteId = athleteId,
            Title = "Why did form dip this week?"
        };
        dbContext.ChatThreads.Add(thread);
        dbContext.ChatMessages.AddRange(
            new ChatMessage
            {
                ChatThreadId = thread.Id.ToString(),
                Role = "user",
                Content = "Why did my form dip this week?"
            },
            new ChatMessage
            {
                ChatThreadId = thread.Id.ToString(),
                Role = "assistant",
                Content = "Your fatigue climbed faster than sleep recovered, especially after the Tuesday threshold bike and Saturday long ride. TODO: Couple this explanation to OpenAI orchestration later while keeping query-first metrics authoritative.",
                ReferenceType = "Plan",
                ReferenceId = currentPlan.Id.ToString()
            });

        dbContext.PublishingJobs.AddRange(
            new PublishingJob
            {
                AthleteId = athleteId,
                TargetConnector = "Garmin",
                ArtifactType = "Workout",
                TargetId = workouts[0].Id.ToString(),
                Status = "Published",
                AttemptCount = 1,
                LastAttemptUtc = DateTimeOffset.UtcNow.AddMinutes(-45),
                LastMessage = "Workout published successfully."
            },
            new PublishingJob
            {
                AthleteId = athleteId,
                TargetConnector = "Garmin",
                ArtifactType = "Plan",
                TargetId = currentPlan.Id.ToString(),
                Status = "Queued",
                AttemptCount = 0,
                LastMessage = "Awaiting athlete approval."
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void SeedBootstrapData()
    {
        const string athleteId = "athlete-demo";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        dbContext.AthleteProfiles.Add(new AthleteProfile
        {
            AthleteId = athleteId,
            DisplayName = "Demo Athlete",
            PrimarySport = "Triathlon",
            Goal = "Connect Garmin to start importing real training data.",
            Location = string.Empty,
            Bio = string.Empty,
            Units = "Metric",
            TimeZone = "Europe/Berlin",
            GarminConnected = false
        });

        dbContext.GarminConnectorAccounts.Add(new GarminConnectorAccount
        {
            AthleteId = athleteId,
            ExternalAthleteId = athleteId,
            Email = string.Empty,
            Status = "NotConnected",
            AuthState = "Disconnected",
            IsConnected = false,
            IsPaused = false,
            CapabilitySummary = "activities, wellness, workouts, plans"
        });

        dbContext.AnalyticsSnapshots.Add(new AthleteAnalyticsSnapshot
        {
            AthleteId = athleteId,
            Day = today,
            PlannedLoad = 0,
            CompletedLoad = 0,
            Fitness = 0,
            Fatigue = 0,
            Form = 0,
            Readiness = 0,
            CompliancePercent = 0
        });

        dbContext.WeeklyPlans.Add(new WeeklyPlan
        {
            AthleteId = athleteId,
            WeekStart = StartOfWeek(today),
            Status = "Draft",
            Summary = "Connect Garmin to generate your first real plan.",
            PlannedLoad = 0,
            Version = 1,
            IsCurrent = true,
            IsApproved = false,
            Rationale = "Bootstrap plan placeholder until imported history is available."
        });
    }

    private static DateOnly StartOfWeek(DateOnly today)
    {
        var diff = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-diff);
    }

    private static AvailabilityBlock CreateAvailability(
        string athleteId,
        string dayOfWeek,
        string windowLabel,
        int minutes)
        => new()
        {
            AthleteId = athleteId,
            DayOfWeek = dayOfWeek,
            WindowLabel = windowLabel,
            AvailableMinutes = minutes
        };

    private static List<PlannedWorkout> BuildPlannedWorkouts(string athleteId, Guid weeklyPlanId, DateOnly monday)
    {
        return
        [
            CreateWorkout(athleteId, weeklyPlanId, monday, 0, "Recovery swim + mobility", "Swim", 2700, 28, "Technique", "Published"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 1, "Bike threshold intervals", "Bike", 5400, 96, "Threshold", "Published"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 2, "Easy endurance run", "Run", 3900, 45, "Aerobic", "Queued"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 3, "Endurance ride before travel", "Bike", 5100, 76, "Endurance", "Queued"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 4, "Short recovery spin", "Bike", 2700, 22, "Recovery", "Queued"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 5, "Long aerobic ride with strength blocks", "Bike", 8100, 148, "Endurance", "Published"),
            CreateWorkout(athleteId, weeklyPlanId, monday, 6, "Long run off steady fatigue", "Run", 6600, 127, "Endurance", "Queued")
        ];
    }

    private static PlannedWorkout CreateWorkout(
        string athleteId,
        Guid weeklyPlanId,
        DateOnly monday,
        int dayOffset,
        string title,
        string sport,
        int durationSeconds,
        int plannedLoad,
        string zoneFocus,
        string publishingState)
    {
        return new PlannedWorkout
        {
            AthleteId = athleteId,
            WeeklyPlanId = weeklyPlanId.ToString(),
            Title = title,
            Sport = sport,
            ScheduledUtc = monday.AddDays(dayOffset).ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(6)), DateTimeKind.Utc),
            DurationSeconds = durationSeconds,
            PlannedLoad = plannedLoad,
            Status = dayOffset < 3 ? "Completed" : "Planned",
            Notes = $"Focus on {zoneFocus.ToLowerInvariant()} execution and clean fueling.",
            ZoneFocus = zoneFocus,
            PublishingState = publishingState
        };
    }

    private static List<ImportedActivity> BuildActivities(string athleteId, List<PlannedWorkout> workouts, DateOnly monday)
    {
        return
        [
            new ImportedActivity
            {
                AthleteId = athleteId,
                ExternalId = "garmin-activity-001",
                PlannedWorkoutId = workouts[5].Id.ToString(),
                Sport = "Bike",
                Title = "Long aerobic ride",
                StartedUtc = monday.AddDays(5).ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(8)), DateTimeKind.Utc),
                DurationSeconds = 8100,
                DistanceMeters = 72400,
                TrainingStressScore = 148,
                AverageHeartRate = 141,
                AveragePowerWatts = 214,
                AverageCadence = 86,
                ElevationGainMeters = 812,
                WeatherSummary = "Cold, dry, light headwind on the return.",
                ComplianceSummary = "Matched planned load and interval intent.",
                RawFileKey = "raw/garmin/activities/garmin-activity-001.fit"
            },
            new ImportedActivity
            {
                AthleteId = athleteId,
                ExternalId = "garmin-activity-002",
                PlannedWorkoutId = workouts[1].Id.ToString(),
                Sport = "Bike",
                Title = "Threshold intervals",
                StartedUtc = monday.AddDays(1).ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(6)), DateTimeKind.Utc),
                DurationSeconds = 4200,
                DistanceMeters = 31800,
                TrainingStressScore = 96,
                AverageHeartRate = 158,
                AveragePowerWatts = 268,
                AverageCadence = 92,
                ElevationGainMeters = 204,
                WeatherSummary = "Indoor trainer session.",
                ComplianceSummary = "Intervals completed, final set slightly faded.",
                RawFileKey = "raw/garmin/activities/garmin-activity-002.fit"
            },
            new ImportedActivity
            {
                AthleteId = athleteId,
                ExternalId = "garmin-activity-003",
                PlannedWorkoutId = workouts[2].Id.ToString(),
                Sport = "Run",
                Title = "Easy endurance run",
                StartedUtc = monday.AddDays(2).ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(18)), DateTimeKind.Utc),
                DurationSeconds = 3840,
                DistanceMeters = 10800,
                TrainingStressScore = 43,
                AverageHeartRate = 146,
                AveragePaceSecondsPerKilometer = 308,
                AverageCadence = 174,
                ElevationGainMeters = 92,
                WeatherSummary = "Calm evening conditions.",
                ComplianceSummary = "Slightly shorter than planned due to tight calves.",
                RawFileKey = "raw/garmin/activities/garmin-activity-003.fit"
            }
        ];
    }
}

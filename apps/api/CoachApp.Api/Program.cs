using CoachApp.Infrastructure;
using CoachApp.Modules.AI;
using CoachApp.Modules.Activities;
using CoachApp.Modules.Analytics;
using CoachApp.Modules.Planning;
using CoachApp.Modules.Publishing;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<DatabaseOptions>(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.Configure<GarminOptions>(builder.Configuration.GetSection(GarminOptions.SectionName));
builder.Services.Configure<MinioOptions>(builder.Configuration.GetSection(MinioOptions.SectionName));
builder.Services.Configure<OpenAiOptions>(builder.Configuration.GetSection(OpenAiOptions.SectionName));
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=localhost;Port=5432;Database=coachapp;Username=coachapp;Password=coachapp";

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (builder.Environment.IsEnvironment("Testing"))
    {
        options.UseInMemoryDatabase("coachapp");
        return;
    }

    options.UseNpgsql(connectionString);
});

builder.Services.AddHangfire(config =>
    config.UsePostgreSqlStorage(storage => storage.UseNpgsqlConnection(connectionString)));
builder.Services.AddHangfireServer(options =>
{
    if (builder.Environment.IsDevelopment())
    {
        options.WorkerCount = 2;
    }
});

builder.Services.AddScoped<SeedDataService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("ui", policy =>
    {
        policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .SetIsOriginAllowed(_ => true);
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataService>();
    await seeder.SeedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ui");

const string athleteId = "athlete-demo";

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "coachapp-api",
    utc = DateTimeOffset.UtcNow
}));

app.MapGet("/api/dashboard", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var profile = await GetProfileAsync(dbContext, cancellationToken);
    var latest = await dbContext.AnalyticsSnapshots
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.Day)
        .FirstAsync(cancellationToken);
    var connector = await dbContext.GarminConnectorAccounts
        .OrderByDescending(x => x.LastSuccessfulSyncUtc)
        .Select(x => new
        {
            x.Status,
            x.LastSuccessfulSyncUtc,
            x.CapabilitySummary
        })
        .FirstAsync(cancellationToken);
    var currentPlan = await GetCurrentPlanAsync(dbContext, cancellationToken);
    var upcoming = await dbContext.PlannedWorkouts
        .Where(x => x.AthleteId == athleteId && x.WeeklyPlanId == currentPlan.Id.ToString())
        .OrderBy(x => x.ScheduledUtc)
        .Take(4)
        .Select(x => new
        {
            id = x.Id,
            x.Title,
            x.Sport,
            x.Status,
            scheduledUtc = x.ScheduledUtc,
            x.PlannedLoad,
            x.PublishingState
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        athlete = new
        {
            profile.DisplayName,
            profile.PrimarySport,
            profile.Goal,
            profile.Location
        },
        hero = new
        {
            title = "Shift Thursday to endurance to protect weekend long run.",
            meta = "Built from load, sleep, soreness, availability, and connector freshness."
        },
        metrics = new[]
        {
            new { key = "plannedLoad", label = "Planned Load", value = latest.PlannedLoad.ToString(), detail = "On target for build week", provenance = "AppDerived" },
            new { key = "readiness", label = "Readiness", value = latest.Readiness.ToString(), detail = "Sleep debt improving", provenance = "AppDerived" },
            new { key = "fitness", label = "Fitness", value = latest.Fitness.ToString(), detail = "Trend holding", provenance = "AppDerived" },
            new { key = "compliance", label = "Compliance", value = $"{latest.CompliancePercent:0}%", detail = "Last 7 days", provenance = "AppDerived" }
        },
        connector = new
        {
            connector = "Garmin",
            connector.Status,
            connector.LastSuccessfulSyncUtc,
            connector.CapabilitySummary
        },
        plan = new
        {
            id = currentPlan.Id,
            currentPlan.Status,
            currentPlan.PlannedLoad,
            currentPlan.Summary,
            currentPlan.Version,
            currentPlan.IsApproved
        },
        upcoming
    });
});

app.MapGet("/api/calendar", async (AppDbContext dbContext, string? weekStart, CancellationToken cancellationToken) =>
{
    var requestedWeek = string.IsNullOrWhiteSpace(weekStart)
        ? StartOfWeek(DateOnly.FromDateTime(DateTime.UtcNow))
        : DateOnly.Parse(weekStart);
    var currentPlan = await GetCurrentPlanAsync(dbContext, cancellationToken);

    var workouts = await dbContext.PlannedWorkouts
        .Where(x => x.AthleteId == athleteId &&
                    x.WeeklyPlanId == currentPlan.Id.ToString() &&
                    DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) >= requestedWeek &&
                    DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) <= requestedWeek.AddDays(6))
        .OrderBy(x => x.ScheduledUtc)
        .ToListAsync(cancellationToken);

    var workoutIds = workouts.Select(x => x.Id.ToString()).ToHashSet();
    var activities = await dbContext.Activities
        .Where(x => x.AthleteId == athleteId &&
                    x.PlannedWorkoutId != null &&
                    workoutIds.Contains(x.PlannedWorkoutId))
        .ToListAsync(cancellationToken);
    var events = await dbContext.AthleteEvents
        .Where(x => x.AthleteId == athleteId &&
                    x.EventDate >= requestedWeek &&
                    x.EventDate <= requestedWeek.AddDays(6))
        .OrderBy(x => x.EventDate)
        .ToListAsync(cancellationToken);
    var availability = await dbContext.AvailabilityBlocks
        .Where(x => x.AthleteId == athleteId)
        .ToListAsync(cancellationToken);

    var days = Enumerable.Range(0, 7)
        .Select(offset =>
        {
            var day = requestedWeek.AddDays(offset);
            var dayName = day.DayOfWeek.ToString();
            var dayWorkouts = workouts.Where(x => DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) == day)
                .Select(x => new
                {
                    id = x.Id,
                    x.Title,
                    x.Sport,
                    x.Status,
                    scheduledUtc = x.ScheduledUtc,
                    x.PlannedLoad,
                    x.ZoneFocus,
                    x.PublishingState,
                    completedActivityId = activities.FirstOrDefault(a => a.PlannedWorkoutId == x.Id.ToString())?.Id
                });
            var dayEvents = events
                .Where(x => x.EventDate == day)
                .Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Priority
                });
            var dayAvailability = availability.FirstOrDefault(x => x.DayOfWeek == dayName);

            return new
            {
                date = day.ToString("yyyy-MM-dd"),
                weekday = dayName[..3].ToUpperInvariant(),
                totalPlannedLoad = dayWorkouts.Sum(x => x.PlannedLoad),
                availableMinutes = dayAvailability?.AvailableMinutes ?? 0,
                availabilityWindow = dayAvailability?.WindowLabel ?? "Unavailable",
                events = dayEvents,
                workouts = dayWorkouts
            };
        });

    return Results.Ok(new
    {
        weekStart = requestedWeek.ToString("yyyy-MM-dd"),
        weekLabel = $"Build Week · {requestedWeek:MMM d} to {requestedWeek.AddDays(6):MMM d}",
        totalPlannedLoad = workouts.Sum(x => x.PlannedLoad),
        totalCompletedSessions = activities.Count,
        days
    });
});

app.MapGet("/api/calendar/month", async (AppDbContext dbContext, string? monthStart, CancellationToken cancellationToken) =>
{
    var requestedMonth = string.IsNullOrWhiteSpace(monthStart)
        ? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)
        : DateOnly.Parse(monthStart);
    requestedMonth = new DateOnly(requestedMonth.Year, requestedMonth.Month, 1);
    var currentPlan = await GetCurrentPlanAsync(dbContext, cancellationToken);

    var gridStart = StartOfWeek(requestedMonth);
    var gridEnd = gridStart.AddDays(41);

    var workouts = await dbContext.PlannedWorkouts
        .Where(x => x.AthleteId == athleteId &&
                    x.WeeklyPlanId == currentPlan.Id.ToString() &&
                    DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) >= gridStart &&
                    DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) <= gridEnd)
        .OrderBy(x => x.ScheduledUtc)
        .ToListAsync(cancellationToken);

    var workoutIds = workouts.Select(x => x.Id.ToString()).ToHashSet();
    var activities = await dbContext.Activities
        .Where(x => x.AthleteId == athleteId &&
                    x.PlannedWorkoutId != null &&
                    workoutIds.Contains(x.PlannedWorkoutId))
        .ToListAsync(cancellationToken);

    var events = await dbContext.AthleteEvents
        .Where(x => x.AthleteId == athleteId &&
                    x.EventDate >= gridStart &&
                    x.EventDate <= gridEnd)
        .OrderBy(x => x.EventDate)
        .ToListAsync(cancellationToken);

    var availability = await dbContext.AvailabilityBlocks
        .Where(x => x.AthleteId == athleteId)
        .ToListAsync(cancellationToken);

    var cells = Enumerable.Range(0, 42)
        .Select(offset =>
        {
            var day = gridStart.AddDays(offset);
            var dayName = day.DayOfWeek.ToString();
            var dayWorkouts = workouts.Where(x => DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) == day).ToList();
            var dayEvents = events.Where(x => x.EventDate == day).ToList();
            var available = availability.FirstOrDefault(x => x.DayOfWeek == dayName);

            return new
            {
                date = day.ToString("yyyy-MM-dd"),
                dayNumber = day.Day,
                inMonth = day.Month == requestedMonth.Month,
                availableMinutes = available?.AvailableMinutes ?? 0,
                totalPlannedLoad = dayWorkouts.Sum(x => x.PlannedLoad),
                eventCount = dayEvents.Count,
                workouts = dayWorkouts.Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Sport,
                    x.Status,
                    x.PlannedLoad,
                    completedActivityId = activities.FirstOrDefault(a => a.PlannedWorkoutId == x.Id.ToString())?.Id
                }),
                events = dayEvents.Select(x => new
                {
                    x.Id,
                    x.Title,
                    x.Priority
                })
            };
        })
        .ToList();

    var weeklySummaries = Enumerable.Range(0, 6)
        .Select(index =>
        {
            var start = gridStart.AddDays(index * 7);
            var end = start.AddDays(6);
            var weekWorkouts = workouts
                .Where(x =>
                {
                    var day = DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime);
                    return day >= start && day <= end;
                })
                .ToList();

            return new
            {
                weekStart = start.ToString("yyyy-MM-dd"),
                label = $"{start:MMM d} - {end:MMM d}",
                plannedLoad = weekWorkouts.Sum(x => x.PlannedLoad),
                workoutCount = weekWorkouts.Count
            };
        })
        .ToList();

    return Results.Ok(new
    {
        monthStart = requestedMonth.ToString("yyyy-MM-dd"),
        monthLabel = $"{requestedMonth:MMMM yyyy}",
        gridStart = gridStart.ToString("yyyy-MM-dd"),
        weeklySummaries,
        cells
    });
});

app.MapGet("/api/workouts/{id:guid}", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var workout = await dbContext.PlannedWorkouts.FirstAsync(x => x.Id == id, cancellationToken);
    var notes = await dbContext.AthleteNotes
        .Where(x => x.ParentType == "Workout" && x.ParentId == id.ToString())
        .Select(x => new { x.Id, x.Content, provenance = x.Provenance.ToString() })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        workout.Id,
        workout.Title,
        workout.Sport,
        workout.Status,
        scheduledUtc = workout.ScheduledUtc,
        workout.DurationSeconds,
        workout.PlannedLoad,
        workout.ZoneFocus,
        brief = workout.Notes,
        workout.PublishingState,
        notes
    });
});

app.MapPut("/api/workouts/{id:guid}/move", async (Guid id, MoveWorkoutRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var workout = await dbContext.PlannedWorkouts.FirstAsync(x => x.Id == id, cancellationToken);
    var newDate = DateOnly.Parse(request.TargetDate);
    workout.ScheduledUtc = newDate.ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(6)), DateTimeKind.Utc);
    workout.UpdatedUtc = DateTimeOffset.UtcNow;
    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(new { workout.Id, scheduledUtc = workout.ScheduledUtc });
});

app.MapPost("/api/workouts/{id:guid}/publish", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var workout = await dbContext.PlannedWorkouts.FirstAsync(x => x.Id == id, cancellationToken);
    workout.PublishingState = "Published";

    dbContext.PublishingJobs.Add(new PublishingJob
    {
        AthleteId = athleteId,
        TargetConnector = "Garmin",
        ArtifactType = "Workout",
        TargetId = id.ToString(),
        Status = "Published",
        AttemptCount = 1,
        LastAttemptUtc = DateTimeOffset.UtcNow,
        LastMessage = "Workout pushed through simulated Garmin publishing."
    });

    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { workout.Id, publishingState = workout.PublishingState });
});

app.MapGet("/api/activities/{id:guid}", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var activity = await dbContext.Activities.FirstAsync(x => x.Id == id, cancellationToken);
    var notes = await dbContext.AthleteNotes
        .Where(x => x.ParentType == "Activity" && x.ParentId == id.ToString())
        .Select(x => new { x.Id, x.Content, provenance = x.Provenance.ToString() })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        activity.Id,
        activity.Title,
        activity.Sport,
        startedUtc = activity.StartedUtc,
        activity.DurationSeconds,
        activity.DistanceMeters,
        activity.TrainingStressScore,
        activity.AverageHeartRate,
        activity.AveragePowerWatts,
        activity.AveragePaceSecondsPerKilometer,
        activity.AverageCadence,
        activity.ElevationGainMeters,
        activity.WeatherSummary,
        activity.ComplianceSummary,
        activity.PlannedWorkoutId,
        notes
    });
});

app.MapGet("/api/analytics/snapshots", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var snapshots = await dbContext.AnalyticsSnapshots
        .Where(x => x.AthleteId == athleteId)
        .OrderBy(x => x.Day)
        .ToListAsync(cancellationToken);

    return Results.Ok(snapshots.Select(x => new
    {
        day = x.Day.ToString("yyyy-MM-dd"),
        x.Fitness,
        x.Fatigue,
        x.Form,
        x.Readiness,
        x.PlannedLoad,
        x.CompletedLoad,
        x.CompliancePercent,
        provenance = x.Provenance.ToString()
    }));
});

app.MapGet("/api/analytics/summary", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var latest = await dbContext.AnalyticsSnapshots
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.Day)
        .FirstAsync(cancellationToken);

    return Results.Ok(new
    {
        headline = "You are absorbing load well, but the model flags accumulated bike fatigue relative to sleep debt.",
        metrics = new
        {
            latest.Fitness,
            latest.Fatigue,
            latest.Form,
            latest.Readiness,
            latest.PlannedLoad,
            latest.CompletedLoad
        }
    });
});

app.MapGet("/api/planning/week", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var plans = await dbContext.WeeklyPlans
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.Version)
        .ToListAsync(cancellationToken);
    var current = plans.First(x => x.IsCurrent);
    var workouts = await dbContext.PlannedWorkouts
        .Where(x => x.WeeklyPlanId == current.Id.ToString())
        .OrderBy(x => x.ScheduledUtc)
        .Select(x => new
        {
            x.Id,
            x.Title,
            x.Sport,
            scheduledUtc = x.ScheduledUtc,
            x.PlannedLoad,
            x.Status,
            x.PublishingState
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        current = new
        {
            current.Id,
            weekStart = current.WeekStart.ToString("yyyy-MM-dd"),
            current.Status,
            current.Summary,
            current.PlannedLoad,
            current.Version,
            current.IsApproved,
            current.Rationale
        },
        versions = plans.Select(x => new
        {
            x.Id,
            weekStart = x.WeekStart.ToString("yyyy-MM-dd"),
            x.Status,
            x.Summary,
            x.PlannedLoad,
            x.Version,
            x.IsCurrent,
            x.IsApproved
        }),
        workouts
    });
});

app.MapPost("/api/planning/week/regenerate", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var current = await GetCurrentPlanAsync(dbContext, cancellationToken);
    current.IsCurrent = false;
    current.Status = "Superseded";

    var nextVersion = current.Version + 1;
    var regenerated = new WeeklyPlan
    {
        AthleteId = athleteId,
        WeekStart = current.WeekStart,
        Status = "Draft",
        PlannedLoad = Math.Max(current.PlannedLoad - 18, 580),
        Summary = "Regenerated draft shifts Thursday intensity down and preserves the Sunday long run.",
        Version = nextVersion,
        IsCurrent = true,
        IsApproved = false,
        Rationale = "Deterministic simulation from fatigue, sleep debt, soreness note, and availability. TODO: Replace with OpenAI-backed orchestration later."
    };
    dbContext.WeeklyPlans.Add(regenerated);

    var currentWorkouts = await dbContext.PlannedWorkouts
        .Where(x => x.WeeklyPlanId == current.Id.ToString())
        .OrderBy(x => x.ScheduledUtc)
        .ToListAsync(cancellationToken);

    foreach (var workout in currentWorkouts)
    {
        dbContext.PlannedWorkouts.Add(new PlannedWorkout
        {
            AthleteId = workout.AthleteId,
            WeeklyPlanId = regenerated.Id.ToString(),
            Title = workout.Title,
            Sport = workout.Sport,
            ScheduledUtc = workout.ScheduledUtc,
            DurationSeconds = workout.DurationSeconds,
            PlannedLoad = Math.Max(18, workout.PlannedLoad - (workout.ZoneFocus == "Threshold" ? 10 : 2)),
            Status = "Planned",
            Notes = workout.Notes,
            ZoneFocus = workout.ZoneFocus,
            PublishingState = "Queued"
        });
    }

    await dbContext.SaveChangesAsync(cancellationToken);

    return Results.Ok(new
    {
        regenerated.Id,
        regenerated.Version,
        regenerated.PlannedLoad,
        regenerated.Summary
    });
});

app.MapPost("/api/planning/week/approve", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var current = await GetCurrentPlanAsync(dbContext, cancellationToken);
    current.IsApproved = true;
    current.Status = "Approved";
    current.UpdatedUtc = DateTimeOffset.UtcNow;

    dbContext.PublishingJobs.Add(new PublishingJob
    {
        AthleteId = athleteId,
        TargetConnector = "Garmin",
        ArtifactType = "Plan",
        TargetId = current.Id.ToString(),
        Status = "Queued",
        AttemptCount = 0,
        LastMessage = "Approved plan queued for simulated Garmin publishing."
    });

    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { current.Id, current.Status, current.IsApproved });
});

app.MapPost("/api/planning/week/adjust-load", async (AdjustLoadRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var current = await GetCurrentPlanAsync(dbContext, cancellationToken);
    current.PlannedLoad = request.TargetLoad;
    current.Summary = $"Adjusted plan load to {request.TargetLoad} while preserving key sessions.";
    current.UpdatedUtc = DateTimeOffset.UtcNow;

    var workouts = await dbContext.PlannedWorkouts
        .Where(x => x.WeeklyPlanId == current.Id.ToString())
        .ToListAsync(cancellationToken);
    var total = workouts.Sum(x => x.PlannedLoad);
    var ratio = total == 0 ? 1 : request.TargetLoad / (double)total;

    foreach (var workout in workouts)
    {
        workout.PlannedLoad = Math.Max(15, (int)Math.Round(workout.PlannedLoad * ratio));
    }

    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { current.Id, current.PlannedLoad, current.Summary });
});

app.MapGet("/api/chat/threads", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var threads = await dbContext.ChatThreads
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.UpdatedUtc)
        .ToListAsync(cancellationToken);

    return Results.Ok(threads.Select(x => new { x.Id, x.Title, x.UpdatedUtc }));
});

app.MapGet("/api/chat/threads/{id:guid}", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var thread = await dbContext.ChatThreads.FirstAsync(x => x.Id == id, cancellationToken);
    var messages = await dbContext.ChatMessages
        .Where(x => x.ChatThreadId == id.ToString())
        .OrderBy(x => x.CreatedUtc)
        .Select(x => new
        {
            x.Id,
            x.Role,
            x.Content,
            x.ReferenceType,
            x.ReferenceId,
            x.CreatedUtc
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(new { thread.Id, thread.Title, messages });
});

app.MapPost("/api/chat/threads/{id:guid}/messages", async (Guid id, CreateChatMessageRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var thread = await dbContext.ChatThreads.FirstAsync(x => x.Id == id, cancellationToken);
    dbContext.ChatMessages.Add(new ChatMessage
    {
        ChatThreadId = id.ToString(),
        Role = "user",
        Content = request.Content
    });

    var analytics = await dbContext.AnalyticsSnapshots
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.Day)
        .FirstAsync(cancellationToken);

    var responseContent = BuildDeterministicChatReply(request.Content, analytics);
    var assistantMessage = new ChatMessage
    {
        ChatThreadId = id.ToString(),
        Role = "assistant",
        Content = $"{responseContent} TODO: Couple this endpoint to OpenAI later while keeping exact metrics query-first.",
        ReferenceType = "Analytics",
        ReferenceId = analytics.Id.ToString()
    };
    dbContext.ChatMessages.Add(assistantMessage);
    thread.UpdatedUtc = DateTimeOffset.UtcNow;

    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { assistantMessage.Id, assistantMessage.Content });
});

app.MapGet("/api/goals-events", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var goals = await dbContext.AthleteGoals
        .Where(x => x.AthleteId == athleteId)
        .OrderBy(x => x.CreatedUtc)
        .ToListAsync(cancellationToken);
    var events = await dbContext.AthleteEvents
        .Where(x => x.AthleteId == athleteId)
        .OrderBy(x => x.EventDate)
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        goals = goals.Select(x => new { x.Id, x.Title, x.GoalType, x.Status, x.Summary }),
        events = events.Select(x => new { x.Id, x.Title, x.EventType, eventDate = x.EventDate.ToString("yyyy-MM-dd"), x.Priority, x.Location, notes = x.Location })
    });
});

app.MapPost("/api/goals-events/goals", async (CreateGoalRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var goal = new AthleteGoal
    {
        AthleteId = athleteId,
        Title = request.Title,
        GoalType = request.GoalType,
        Status = request.Status,
        Summary = request.Summary
    };

    dbContext.AthleteGoals.Add(goal);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { goal.Id, goal.Title, goal.GoalType, goal.Status, goal.Summary });
});

app.MapPut("/api/goals-events/goals/{id:guid}", async (Guid id, UpdateGoalRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var goal = await dbContext.AthleteGoals.FirstAsync(x => x.Id == id, cancellationToken);
    goal.Title = request.Title;
    goal.GoalType = request.GoalType;
    goal.Status = request.Status;
    goal.Summary = request.Summary;
    goal.UpdatedUtc = DateTimeOffset.UtcNow;
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { goal.Id, goal.Title, goal.GoalType, goal.Status, goal.Summary });
});

app.MapDelete("/api/goals-events/goals/{id:guid}", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var goal = await dbContext.AthleteGoals.FirstAsync(x => x.Id == id, cancellationToken);
    dbContext.AthleteGoals.Remove(goal);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
});

app.MapPost("/api/goals-events/events", async (CreateEventRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var athleteEvent = new AthleteEvent
    {
        AthleteId = athleteId,
        Title = request.Title,
        EventType = request.EventType,
        EventDate = DateOnly.Parse(request.EventDate),
        Priority = request.Priority,
        Location = request.Location
    };

    dbContext.AthleteEvents.Add(athleteEvent);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { athleteEvent.Id, athleteEvent.Title, athleteEvent.EventType, eventDate = athleteEvent.EventDate.ToString("yyyy-MM-dd"), athleteEvent.Priority, athleteEvent.Location });
});

app.MapPut("/api/goals-events/events/{id:guid}", async (Guid id, UpdateEventRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var athleteEvent = await dbContext.AthleteEvents.FirstAsync(x => x.Id == id, cancellationToken);
    athleteEvent.Title = request.Title;
    athleteEvent.EventType = request.EventType;
    athleteEvent.EventDate = DateOnly.Parse(request.EventDate);
    athleteEvent.Priority = request.Priority;
    athleteEvent.Location = request.Location;
    athleteEvent.UpdatedUtc = DateTimeOffset.UtcNow;
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { athleteEvent.Id, athleteEvent.Title, athleteEvent.EventType, eventDate = athleteEvent.EventDate.ToString("yyyy-MM-dd"), athleteEvent.Priority, athleteEvent.Location });
});

app.MapDelete("/api/goals-events/events/{id:guid}", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var athleteEvent = await dbContext.AthleteEvents.FirstAsync(x => x.Id == id, cancellationToken);
    dbContext.AthleteEvents.Remove(athleteEvent);
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.NoContent();
});

app.MapGet("/api/availability", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var availability = await dbContext.AvailabilityBlocks
        .Where(x => x.AthleteId == athleteId)
        .OrderBy(x => x.DayOfWeek)
        .ToListAsync(cancellationToken);
    var constraints = await dbContext.ConstraintNotes
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.Severity)
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        availability = availability.Select(x => new { x.Id, x.DayOfWeek, x.WindowLabel, x.AvailableMinutes }),
        constraints = constraints.Select(x => new { x.Id, x.Category, x.Content, x.Severity })
    });
});

app.MapPut("/api/availability", async (UpdateAvailabilityRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var block = await dbContext.AvailabilityBlocks.FirstAsync(x => x.Id == request.BlockId, cancellationToken);
    block.AvailableMinutes = request.AvailableMinutes;
    block.WindowLabel = request.WindowLabel;
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { block.Id, block.AvailableMinutes, block.WindowLabel });
});

app.MapGet("/api/connectors", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var connectors = await dbContext.GarminConnectorAccounts
        .OrderByDescending(x => x.LastSuccessfulSyncUtc)
        .Select(x => new
        {
            id = x.Id,
            connector = "Garmin",
            x.Status,
            x.LastSuccessfulSyncUtc,
            x.CapabilitySummary
        })
        .ToListAsync(cancellationToken);
    var publishing = await dbContext.PublishingJobs
        .Where(x => x.AthleteId == athleteId)
        .OrderByDescending(x => x.CreatedUtc)
        .Select(x => new
        {
            x.Id,
            x.ArtifactType,
            x.TargetId,
            x.Status,
            x.AttemptCount,
            x.LastAttemptUtc,
            x.LastMessage
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        connectors,
        publishing
    });
});

app.MapPost("/api/connectors/sync", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var connectorId = await dbContext.GarminConnectorAccounts
        .OrderByDescending(x => x.LastSuccessfulSyncUtc)
        .Select(x => x.Id)
        .FirstAsync(cancellationToken);
    var syncUtc = DateTimeOffset.UtcNow;

    await dbContext.GarminConnectorAccounts
        .Where(x => x.Id == connectorId)
        .ExecuteUpdateAsync(
            setters => setters
                .SetProperty(x => x.LastSuccessfulSyncUtc, syncUtc)
                .SetProperty(x => x.UpdatedUtc, syncUtc),
            cancellationToken);

    return Results.Ok(new { Id = connectorId, LastSuccessfulSyncUtc = syncUtc });
});

app.MapPost("/api/connectors/publishing/{id:guid}/retry", async (Guid id, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var job = await dbContext.PublishingJobs.FirstAsync(x => x.Id == id, cancellationToken);
    job.AttemptCount += 1;
    job.Status = "Published";
    job.LastAttemptUtc = DateTimeOffset.UtcNow;
    job.LastMessage = "Retry succeeded through deterministic publish simulation.";
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { job.Id, job.Status, job.AttemptCount, job.LastMessage });
});

app.MapGet("/api/profile", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var profile = await GetProfileAsync(dbContext, cancellationToken);
    return Results.Ok(new
    {
        profile.Id,
        profile.DisplayName,
        profile.PrimarySport,
        profile.Goal,
        profile.Location,
        profile.Bio,
        profile.Units,
        profile.TimeZone,
        profile.GarminConnected
    });
});

app.MapPut("/api/profile", async (UpdateProfileRequest request, AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    var profile = await GetProfileAsync(dbContext, cancellationToken);
    profile.DisplayName = request.DisplayName;
    profile.Goal = request.Goal;
    profile.Bio = request.Bio;
    profile.Units = request.Units;
    profile.UpdatedUtc = DateTimeOffset.UtcNow;
    await dbContext.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { profile.Id, profile.DisplayName, profile.Goal, profile.Bio, profile.Units });
});

app.MapGet("/api/config/status", (IConfiguration configuration) => Results.Ok(new
{
    openAiConfigured = !string.IsNullOrWhiteSpace(configuration["OpenAI:ApiKey"]),
    garminConfigured = !string.IsNullOrWhiteSpace(configuration["Garmin:ClientId"])
}));

app.UseHttpsRedirection();
app.UseHangfireDashboard("/jobs");

app.Run();

static DateOnly StartOfWeek(DateOnly today)
{
    var diff = ((int)today.DayOfWeek + 6) % 7;
    return today.AddDays(-diff);
}

static async Task<CoachApp.Modules.Identity.AthleteProfile> GetProfileAsync(AppDbContext dbContext, CancellationToken cancellationToken)
{
    return await dbContext.AthleteProfiles.FirstAsync(x => x.AthleteId == "athlete-demo", cancellationToken);
}

static async Task<WeeklyPlan> GetCurrentPlanAsync(AppDbContext dbContext, CancellationToken cancellationToken)
{
    return await dbContext.WeeklyPlans
        .Where(x => x.AthleteId == athleteId && x.IsCurrent)
        .OrderByDescending(x => x.Version)
        .FirstAsync(cancellationToken);
}

static string BuildDeterministicChatReply(string prompt, AthleteAnalyticsSnapshot analytics)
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

public sealed record MoveWorkoutRequest(string TargetDate);

public sealed record AdjustLoadRequest(int TargetLoad);

public sealed record CreateChatMessageRequest(string Content);

public sealed record CreateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record UpdateGoalRequest(string Title, string GoalType, string Status, string Summary);

public sealed record CreateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

public sealed record UpdateEventRequest(string Title, string EventType, string EventDate, string Priority, string Location);

public sealed record UpdateAvailabilityRequest(Guid BlockId, int AvailableMinutes, string WindowLabel);

public sealed record UpdateProfileRequest(string DisplayName, string Goal, string Bio, string Units);

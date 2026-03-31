using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoachApp.Modules.Activities;
using CoachApp.Modules.Analytics;
using CoachApp.Modules.Connectors;
using CoachApp.Modules.Connectors.Application.Services;
using CoachApp.Modules.Identity;
using CoachApp.Modules.Ingestion;
using CoachApp.Modules.Planning;
using CoachApp.Modules.Publishing;
using CoachApp.Modules.Wellness;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CoachApp.Infrastructure.Garmin;

public sealed class GarminConnectorService(
    AppDbContext dbContext,
    IOptions<GarminOptions> garminOptions,
    ILogger<GarminConnectorService> logger) : IGarminConnectorService
{
    private readonly GarminOptions options = garminOptions.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GarminLoginResult> StartLoginAsync(Guid userId, string email, string password, bool isChinaAccount, CancellationToken cancellationToken)
    {
        var account = await GetOrCreateAccountAsync(userId, email, isChinaAccount, cancellationToken);

        try
        {
            var client = GarminPrivateApiClient.Create(options, isChinaAccount);
            var result = await client.StartLoginAsync(email, password, cancellationToken);

            if (result.RequiresMfa)
            {
                account.Email = email;
                account.Domain = isChinaAccount ? options.ChinaDomain : options.Domain;
                account.IsChinaAccount = isChinaAccount;
                account.Status = "NeedsMfa";
                account.AuthState = "MfaRequired";
                account.IsConnected = false;
                account.MfaMethod = result.PendingMfaState?.MfaMethod ?? "email";
                account.PendingMfaStateJson = JsonSerializer.Serialize(result.PendingMfaState, JsonOptions);
                account.LastFailureCode = string.Empty;
                account.LastFailureMessage = string.Empty;
                account.UpdatedUtc = DateTimeOffset.UtcNow;
                await dbContext.SaveChangesAsync(cancellationToken);
                return new GarminLoginResult(account.Id, account.AuthState, account.IsConnected, true, "Garmin login requires MFA.");
            }

            await ApplyAuthenticatedStateAsync(account, result, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new GarminLoginResult(account.Id, account.AuthState, account.IsConnected, false, "Garmin login completed.");
        }
        catch (Exception ex)
        {
            MarkFailure(account, "auth_login_failed", ex.Message);
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    public async Task<GarminLoginResult> CompleteMfaAsync(Guid userId, string code, CancellationToken cancellationToken)
    {
        var account = await GetRequiredAccountAsync(userId, cancellationToken);
        if (string.IsNullOrWhiteSpace(account.PendingMfaStateJson))
        {
            throw new InvalidOperationException("Garmin connector does not have a pending MFA challenge.");
        }

        try
        {
            var state = JsonSerializer.Deserialize<GarminPrivateApiClient.PendingMfaState>(account.PendingMfaStateJson, JsonOptions)
                ?? throw new InvalidOperationException("Garmin pending MFA state was invalid.");
            var client = GarminPrivateApiClient.FromPendingMfaState(options, state);
            var result = await client.CompleteMfaAsync(state, code, cancellationToken);

            await ApplyAuthenticatedStateAsync(account, result, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new GarminLoginResult(account.Id, account.AuthState, account.IsConnected, false, "Garmin MFA completed.");
        }
        catch (Exception ex)
        {
            MarkFailure(account, "auth_mfa_failed", ex.Message);
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    public Task<GarminSyncExecutionResult> RunBackfillAsync(Guid userId, CancellationToken cancellationToken)
    {
        return RunSyncAsync(userId, "Backfill", DateTimeOffset.UtcNow.AddDays(-options.BackfillDays), DateTimeOffset.UtcNow, cancellationToken);
    }

    public Task<GarminSyncExecutionResult> RunIncrementalSyncAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var start = now.AddDays(-options.IncrementalActivityLookbackDays);
        return RunSyncAsync(userId, "Incremental", start, now, cancellationToken);
    }

    public async Task<GarminPauseResult> SetPausedAsync(Guid userId, bool isPaused, CancellationToken cancellationToken)
    {
        var account = await GetRequiredAccountAsync(userId, cancellationToken);
        account.IsPaused = isPaused;
        account.PausedUtc = isPaused ? DateTimeOffset.UtcNow : null;
        account.Status = isPaused ? "Paused" : (account.IsConnected ? "Connected" : "Disconnected");
        account.UpdatedUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new GarminPauseResult(account.Id, account.IsPaused, account.Status, isPaused ? "Garmin sync paused." : "Garmin sync resumed.");
    }

    public async Task<GarminPublishingExecutionResult> RetryPublishingJobAsync(Guid publishingJobId, Guid userId, CancellationToken cancellationToken)
    {
        var job = await dbContext.PublishingJobs.FirstOrDefaultAsync(x => x.Id == publishingJobId, cancellationToken)
            ?? throw new InvalidOperationException($"Publishing job {publishingJobId} was not found.");
        var account = await GetRequiredAccountForAthleteAsync(job.AthleteId, cancellationToken);
        if (account.UserId != userId)
        {
            throw new InvalidOperationException($"Publishing job {publishingJobId} was not found.");
        }
        var client = GarminPrivateApiClient.FromAccount(options, account);

        try
        {
            await PublishJobAsync(client, account, job, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new GarminPublishingExecutionResult(job.Id, job.Status, job.AttemptCount, job.LastMessage);
        }
        catch (Exception ex)
        {
            job.Status = "Failed";
            job.LastFailureCode = "publishing_retry_failed";
            job.LastFailureMessage = ex.Message;
            job.LastMessage = ex.Message;
            job.LastAttemptUtc = DateTimeOffset.UtcNow;
            job.AttemptCount += 1;
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    public async Task RunIncrementalBackgroundAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            await RunIncrementalSyncAsync(userId, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Garmin incremental background sync failed for user {UserId}", userId);
        }
    }

    public async Task RunIncrementalForAllUsersAsync(CancellationToken cancellationToken)
    {
        var accounts = await dbContext.GarminConnectorAccounts
            .Where(x => x.UserId != Guid.Empty && x.IsConnected && !x.IsPaused && x.AuthState == "Authenticated" && x.AthleteId != string.Empty)
            .ToListAsync(cancellationToken);

        foreach (var account in accounts)
        {
            await RunIncrementalBackgroundAsync(account.UserId, cancellationToken);
        }
    }

    private async Task<GarminSyncExecutionResult> RunSyncAsync(Guid userId, string syncType, DateTimeOffset windowStartUtc, DateTimeOffset windowEndUtc, CancellationToken cancellationToken)
    {
        var account = await GetRequiredAccountAsync(userId, cancellationToken);
        if (string.IsNullOrWhiteSpace(account.AthleteId))
        {
            throw new InvalidOperationException("Garmin connector is not linked to an athlete profile yet.");
        }

        var athleteId = account.AthleteId;
        if (account.IsPaused)
        {
            return new GarminSyncExecutionResult(account.Id, syncType, "Paused", account.LastSuccessfulSyncUtc, "Garmin sync is paused.");
        }

        var syncJob = new SyncJob
        {
            AthleteId = athleteId,
            ConnectorName = "Garmin",
            SyncType = syncType,
            Domain = "all",
            WindowStartUtc = windowStartUtc,
            WindowEndUtc = windowEndUtc,
            Status = "Running",
            AttemptCount = 1,
            StartedUtc = DateTimeOffset.UtcNow
        };
        dbContext.SyncJobs.Add(syncJob);

        account.LastAttemptedSyncUtc = DateTimeOffset.UtcNow;
        account.Status = "Syncing";
        account.UpdatedUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var client = GarminPrivateApiClient.FromAccount(options, account);
        try
        {
            await SyncActivitiesAsync(client, account, syncJob, DateOnly.FromDateTime(windowStartUtc.UtcDateTime), DateOnly.FromDateTime(windowEndUtc.UtcDateTime), cancellationToken);

            var wellnessStart = syncType == "Backfill"
                ? DateOnly.FromDateTime(windowStartUtc.UtcDateTime)
                : DateOnly.FromDateTime(windowEndUtc.AddDays(-options.IncrementalWellnessLookbackDays).UtcDateTime);
            await SyncWellnessAsync(client, account, syncJob, wellnessStart, DateOnly.FromDateTime(windowEndUtc.UtcDateTime), cancellationToken);

            await RecomputeAnalyticsAsync(athleteId, DateOnly.FromDateTime(windowStartUtc.UtcDateTime), DateOnly.FromDateTime(windowEndUtc.UtcDateTime), cancellationToken);
            await ProcessPublishingQueueAsync(client, account, cancellationToken);

            syncJob.Status = "Completed";
            syncJob.CompletedUtc = DateTimeOffset.UtcNow;
            account.LastSuccessfulSyncUtc = syncJob.CompletedUtc;
            account.Status = "Connected";
            account.AuthState = "Authenticated";
            account.IsConnected = true;
            account.LastFailureCode = string.Empty;
            account.LastFailureMessage = string.Empty;
            account.UpdatedUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);

            return new GarminSyncExecutionResult(account.Id, syncType, syncJob.Status, account.LastSuccessfulSyncUtc, $"Garmin {syncType.ToLowerInvariant()} sync completed.");
        }
        catch (Exception ex)
        {
            syncJob.Status = "Failed";
            syncJob.LastError = ex.Message;
            syncJob.CompletedUtc = DateTimeOffset.UtcNow;
            MarkFailure(account, "sync_failed", ex.Message);
            account.IsPaused = true;
            account.PausedUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    private async Task SyncActivitiesAsync(
        GarminPrivateApiClient client,
        GarminConnectorAccount account,
        SyncJob syncJob,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken)
    {
        var activities = await client.GetActivitiesByDateAsync(account, startDate, endDate, cancellationToken);
        logger.LogInformation(
            "Garmin backfill fetched {Count} activity summaries for athlete {AthleteId} between {StartDate} and {EndDate}",
            activities.Count,
            account.AthleteId,
            startDate,
            endDate);

        var processed = 0;
        foreach (var node in activities)
        {
            if (node is not JsonObject summary)
            {
                continue;
            }

            var externalId = ReadString(summary, "activityId");
            if (string.IsNullOrWhiteSpace(externalId))
            {
                continue;
            }

            var activity = await dbContext.Activities.FirstOrDefaultAsync(x => x.ExternalId == externalId, cancellationToken);
            var isNew = activity is null;
            activity ??= new ImportedActivity
            {
                ExternalId = externalId,
                AthleteId = account.AthleteId,
                Sport = ReadActivitySport(summary),
                Title = ReadString(summary, "activityName", "Untitled Garmin Activity")
            };

            MapActivitySummary(activity, summary);

            if (isNew)
            {
                dbContext.Activities.Add(activity);
            }

            var detailNode = await client.GetActivityDetailsAsync(account, externalId, cancellationToken) as JsonObject;
            MapActivityDetail(activity, detailNode);

            await SyncLapsAndSplitsAsync(activity, detailNode, cancellationToken);
            await SyncDeviceMetadataAsync(activity, detailNode, cancellationToken);
            await SyncActivityFileAsync(client, account, activity, cancellationToken);

            processed += 1;
            syncJob.Cursor = $"activities:{processed}/{activities.Count}:{externalId}";
            syncJob.UpdatedUtc = DateTimeOffset.UtcNow;
            logger.LogInformation(
                "Garmin backfill processed activity {Processed}/{Total} for athlete {AthleteId}: {ExternalId}",
                processed,
                activities.Count,
                account.AthleteId,
                externalId);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SyncWellnessAsync(
        GarminPrivateApiClient client,
        GarminConnectorAccount account,
        SyncJob syncJob,
        DateOnly startDate,
        DateOnly endDate,
        CancellationToken cancellationToken)
    {
        JsonNode? bodyBatteryNode = null;
        try
        {
            bodyBatteryNode = await client.GetBodyBatteryAsync(account, startDate, endDate, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Garmin body battery import failed for athlete {AthleteId} between {StartDate} and {EndDate}", account.AthleteId, startDate, endDate);
        }

        var bodyBatteryLookup = BuildBodyBatteryLookup(bodyBatteryNode);
        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;
        var processedDays = 0;

        for (var day = startDate; day <= endDate; day = day.AddDays(1))
        {
            JsonObject? sleepNode = null;
            JsonNode? rhrNode = null;
            JsonObject? stressNode = null;

            try
            {
                sleepNode = await client.GetSleepDataAsync(account, day, cancellationToken) as JsonObject;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Garmin sleep import failed for athlete {AthleteId} on {Day}", account.AthleteId, day);
            }

            try
            {
                rhrNode = await client.GetRestingHeartRateDataAsync(account, day, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Garmin resting heart rate import failed for athlete {AthleteId} on {Day}", account.AthleteId, day);
            }

            try
            {
                stressNode = await client.GetStressDataAsync(account, day, cancellationToken) as JsonObject;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Garmin stress import failed for athlete {AthleteId} on {Day}", account.AthleteId, day);
            }

            bodyBatteryLookup.TryGetValue(day, out var bodyBatteryNodeForDay);

            UpsertSleep(account.AthleteId, day, sleepNode);
            UpsertRestingHeartRate(account.AthleteId, day, rhrNode);
            UpsertStress(account.AthleteId, day, stressNode);
            UpsertBodyBattery(account.AthleteId, day, bodyBatteryNodeForDay);
            UpsertWellnessSummary(account.AthleteId, day);

            processedDays += 1;
            syncJob.Cursor = $"wellness:{processedDays}/{totalDays}:{day:yyyy-MM-dd}";
            syncJob.UpdatedUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task ProcessPublishingQueueAsync(GarminPrivateApiClient client, GarminConnectorAccount account, CancellationToken cancellationToken)
    {
        var jobs = await dbContext.PublishingJobs
            .Where(x => x.AthleteId == account.AthleteId && (x.Status == "Queued" || x.Status == "RetryQueued"))
            .OrderBy(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        foreach (var job in jobs)
        {
            await PublishJobAsync(client, account, job, cancellationToken);
        }
    }

    private async Task PublishJobAsync(GarminPrivateApiClient client, GarminConnectorAccount account, PublishingJob job, CancellationToken cancellationToken)
    {
        job.LastAttemptUtc = DateTimeOffset.UtcNow;
        job.AttemptCount += 1;

        if (job.ArtifactType == "Workout")
        {
            var workoutId = Guid.Parse(job.TargetId);
            var workout = await dbContext.PlannedWorkouts.FirstOrDefaultAsync(x => x.Id == workoutId, cancellationToken)
                ?? throw new InvalidOperationException($"Planned workout {workoutId} was not found.");
            var uploaded = await client.UploadWorkoutAsync(account, BuildWorkoutPayload(workout), cancellationToken) as JsonObject;
            var externalWorkoutId = ReadString(uploaded, "workoutId");
            if (string.IsNullOrWhiteSpace(externalWorkoutId))
            {
                throw new InvalidOperationException("Garmin workout upload did not return a workout id.");
            }

            var scheduleResponse = await client.ScheduleWorkoutAsync(account, externalWorkoutId, DateOnly.FromDateTime(workout.ScheduledUtc.UtcDateTime), cancellationToken) as JsonObject;
            job.ExternalArtifactId = externalWorkoutId;
            job.ExternalScheduleId = ReadString(scheduleResponse, "workoutScheduleId");
            job.Status = "Published";
            job.LastFailureCode = string.Empty;
            job.LastFailureMessage = string.Empty;
            job.LastMessage = "Workout uploaded and scheduled in Garmin.";
            workout.PublishingState = "Published";
            workout.UpdatedUtc = DateTimeOffset.UtcNow;
            return;
        }

        if (job.ArtifactType == "Plan")
        {
            var planId = Guid.Parse(job.TargetId);
            var plan = await dbContext.WeeklyPlans.FirstOrDefaultAsync(x => x.Id == planId, cancellationToken)
                ?? throw new InvalidOperationException($"Weekly plan {planId} was not found.");
            var workouts = await dbContext.PlannedWorkouts.Where(x => x.WeeklyPlanId == planId.ToString()).OrderBy(x => x.ScheduledUtc).ToListAsync(cancellationToken);

            foreach (var workout in workouts)
            {
                var existingJob = await dbContext.PublishingJobs.FirstOrDefaultAsync(
                    x => x.AthleteId == plan.AthleteId && x.ArtifactType == "Workout" && x.TargetId == workout.Id.ToString(),
                    cancellationToken);

                existingJob ??= new PublishingJob
                {
                    AthleteId = plan.AthleteId,
                    TargetConnector = "Garmin",
                    ArtifactType = "Workout",
                    TargetId = workout.Id.ToString(),
                    Status = "Queued",
                    LastMessage = "Queued from weekly plan publish."
                };

                if (existingJob.Id == Guid.Empty || !dbContext.PublishingJobs.Local.Any(x => x.Id == existingJob.Id))
                {
                    if (await dbContext.PublishingJobs.AllAsync(x => x.Id != existingJob.Id, cancellationToken))
                    {
                        dbContext.PublishingJobs.Add(existingJob);
                    }
                }

                if (existingJob.Status != "Published")
                {
                    await PublishJobAsync(client, account, existingJob, cancellationToken);
                }
            }

            job.Status = workouts.All(x => x.PublishingState == "Published") ? "Published" : "Partial";
            job.LastFailureCode = string.Empty;
            job.LastFailureMessage = string.Empty;
            job.LastMessage = "Weekly plan published by pushing each workout to Garmin.";
            return;
        }

        throw new InvalidOperationException($"Unsupported publishing artifact type '{job.ArtifactType}'.");
    }

    private async Task RecomputeAnalyticsAsync(string athleteId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        for (var day = startDate; day <= endDate; day = day.AddDays(1))
        {
            var dayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            var dayEnd = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

            var plannedLoad = await dbContext.PlannedWorkouts
                .Where(x => x.AthleteId == athleteId && x.ScheduledUtc >= dayStart && x.ScheduledUtc < dayEnd)
                .SumAsync(x => (int?)x.PlannedLoad, cancellationToken) ?? 0;

            var completedActivities = await dbContext.Activities
                .Where(x => x.AthleteId == athleteId && x.StartedUtc >= dayStart && x.StartedUtc < dayEnd)
                .ToListAsync(cancellationToken);
            var completedLoad = completedActivities.Sum(x => (int)Math.Round((double)(x.TrainingStressScore ?? (x.DurationSeconds / 60m))));

            var trailing42Start = new DateTimeOffset(day.AddDays(-41).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            var trailing7Start = new DateTimeOffset(day.AddDays(-6).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            var trailingActivities = await dbContext.Activities
                .Where(x => x.AthleteId == athleteId && x.StartedUtc >= trailing42Start && x.StartedUtc < dayEnd)
                .ToListAsync(cancellationToken);
            var trailing7Activities = trailingActivities.Where(x => x.StartedUtc >= trailing7Start).ToList();

            var fitness = trailingActivities.Count == 0 ? 0 : (int)Math.Round(trailingActivities.Average(x => (double)(x.TrainingStressScore ?? (x.DurationSeconds / 60m))));
            var fatigue = trailing7Activities.Count == 0 ? 0 : (int)Math.Round(trailing7Activities.Average(x => (double)(x.TrainingStressScore ?? (x.DurationSeconds / 60m))));
            var form = fitness - fatigue;

            var wellness = await dbContext.WellnessSummaries.FirstOrDefaultAsync(x => x.AthleteId == athleteId && x.Day == day, cancellationToken);
            var readiness = wellness is null
                ? Math.Clamp(50 + form, 0, 100)
                : Math.Clamp(wellness.BodyBattery - wellness.StressScore + (wellness.SleepSeconds / 1800), 0, 100);
            var compliance = plannedLoad <= 0 ? 100m : Math.Clamp(Math.Round(completedLoad * 100m / plannedLoad, 2), 0m, 200m);

            var snapshot = await dbContext.AnalyticsSnapshots.FirstOrDefaultAsync(x => x.AthleteId == athleteId && x.Day == day, cancellationToken)
                ?? new AthleteAnalyticsSnapshot
                {
                    AthleteId = athleteId,
                    Day = day
                };

            snapshot.PlannedLoad = plannedLoad;
            snapshot.CompletedLoad = completedLoad;
            snapshot.Fitness = fitness;
            snapshot.Fatigue = fatigue;
            snapshot.Form = form;
            snapshot.Readiness = readiness;
            snapshot.CompliancePercent = compliance;
            snapshot.UpdatedUtc = DateTimeOffset.UtcNow;

            if (await dbContext.AnalyticsSnapshots.AllAsync(x => x.Id != snapshot.Id, cancellationToken))
            {
                dbContext.AnalyticsSnapshots.Add(snapshot);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SyncActivityFileAsync(GarminPrivateApiClient client, GarminConnectorAccount account, ImportedActivity activity, CancellationToken cancellationToken)
    {
        var download = await client.DownloadPrimaryActivityFileAsync(account, activity.ExternalId, cancellationToken);
        if (download is null)
        {
            return;
        }

        Directory.CreateDirectory(options.RawFilesRoot);
        var fileName = $"{activity.ExternalId}{download.Extension}";
        var absolutePath = Path.Combine(options.RawFilesRoot, fileName);
        await File.WriteAllBytesAsync(absolutePath, download.Content, cancellationToken);

        var file = await dbContext.ActivityFiles.FirstOrDefaultAsync(x => x.ImportedActivityId == activity.Id && x.IsPrimary, cancellationToken)
            ?? new ImportedActivityFile
            {
                ImportedActivityId = activity.Id,
                FileType = download.FileType,
                BlobKey = absolutePath,
                ContentType = download.ContentType,
                IsPrimary = true
            };

        file.FileType = download.FileType;
        file.BlobKey = absolutePath;
        file.ContentType = download.ContentType;
        file.DownloadedUtc = DateTimeOffset.UtcNow;
        file.Checksum = Convert.ToHexString(SHA256.HashData(download.Content));
        activity.RawFileKey = absolutePath;

        if (await dbContext.ActivityFiles.AllAsync(x => x.Id != file.Id, cancellationToken))
        {
            dbContext.ActivityFiles.Add(file);
        }
    }

    private async Task SyncLapsAndSplitsAsync(ImportedActivity activity, JsonObject? detailNode, CancellationToken cancellationToken)
    {
        if (detailNode is null)
        {
            return;
        }

        if (detailNode["lapDTOs"] is JsonArray laps)
        {
            dbContext.ActivityLaps.RemoveRange(dbContext.ActivityLaps.Where(x => x.ImportedActivityId == activity.Id));
            foreach (var (lapNode, index) in laps.Select((value, idx) => (value as JsonObject, idx + 1)))
            {
                if (lapNode is null)
                {
                    continue;
                }

                dbContext.ActivityLaps.Add(new ImportedActivityLap
                {
                    ImportedActivityId = activity.Id,
                    LapIndex = index,
                    DurationSeconds = ReadInt(lapNode, "duration", 0),
                    DistanceMeters = ReadDecimal(lapNode, "distance", 0m),
                    AverageHeartRate = ReadNullableDecimal(lapNode, "averageHR"),
                    AveragePowerWatts = ReadNullableDecimal(lapNode, "averagePower"),
                    AverageCadence = ReadNullableInt(lapNode, "averageRunCadence"),
                    ElevationGainMeters = ReadInt(lapNode, "elevationGain", 0)
                });
            }
        }

        if (detailNode["splitSummaries"] is JsonArray splits)
        {
            dbContext.ActivitySplits.RemoveRange(dbContext.ActivitySplits.Where(x => x.ImportedActivityId == activity.Id));
            foreach (var (splitNode, index) in splits.Select((value, idx) => (value as JsonObject, idx + 1)))
            {
                if (splitNode is null)
                {
                    continue;
                }

                dbContext.ActivitySplits.Add(new ImportedActivitySplit
                {
                    ImportedActivityId = activity.Id,
                    SplitIndex = index,
                    SplitType = ReadString(splitNode, "splitType", "distance"),
                    DurationSeconds = ReadInt(splitNode, "duration", 0),
                    DistanceMeters = ReadDecimal(splitNode, "distance", 0m),
                    AverageHeartRate = ReadNullableDecimal(splitNode, "averageHR"),
                    AveragePowerWatts = ReadNullableDecimal(splitNode, "averagePower")
                });
            }
        }

        await Task.CompletedTask;
    }

    private async Task SyncDeviceMetadataAsync(ImportedActivity activity, JsonObject? detailNode, CancellationToken cancellationToken)
    {
        if (detailNode?["metadataDTO"] is not JsonObject metadata)
        {
            return;
        }

        var device = await dbContext.ActivityDeviceMetadata.FirstOrDefaultAsync(x => x.ImportedActivityId == activity.Id, cancellationToken)
            ?? new ImportedActivityDeviceMetadata
            {
                ImportedActivityId = activity.Id
            };

        device.DeviceId = ReadString(metadata, "deviceId");
        device.Manufacturer = ReadString(metadata, "manufacturer");
        device.Product = ReadString(metadata, "productName");
        device.SoftwareVersion = ReadString(metadata, "softwareVersion");

        if (await dbContext.ActivityDeviceMetadata.AllAsync(x => x.Id != device.Id, cancellationToken))
        {
            dbContext.ActivityDeviceMetadata.Add(device);
        }
    }

    private void UpsertSleep(string athleteId, DateOnly day, JsonObject? sleepNode)
    {
        var entity = dbContext.SleepSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.SleepSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? new ImportedSleepSummary
            {
                AthleteId = athleteId,
                Day = day
            };

        entity.SleepSeconds = ReadInt(sleepNode, "sleepTimeSeconds", entity.SleepSeconds);
        entity.DeepSleepSeconds = ReadInt(sleepNode, "deepSleepSeconds", entity.DeepSleepSeconds);
        entity.LightSleepSeconds = ReadInt(sleepNode, "lightSleepSeconds", entity.LightSleepSeconds);
        entity.RemSleepSeconds = ReadInt(sleepNode, "remSleepSeconds", entity.RemSleepSeconds);
        entity.AwakeSeconds = ReadInt(sleepNode, "awakeSleepSeconds", entity.AwakeSeconds);
        entity.SleepStartUtc = ReadNullableDateTimeOffset(sleepNode, "sleepStartTimestampGMT");
        entity.SleepEndUtc = ReadNullableDateTimeOffset(sleepNode, "sleepEndTimestampGMT");

        if (entity.Id == Guid.Empty || !dbContext.SleepSummaries.Local.Any(x => x.Id == entity.Id))
        {
            if (dbContext.SleepSummaries.All(x => x.Id != entity.Id))
            {
                dbContext.SleepSummaries.Add(entity);
            }
        }
    }

    private void UpsertRestingHeartRate(string athleteId, DateOnly day, JsonNode? rhrNode)
    {
        var entity = dbContext.RestingHeartRateSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.RestingHeartRateSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? new ImportedRestingHeartRateSummary
            {
                AthleteId = athleteId,
                Day = day
            };

        entity.RestingHeartRate = ExtractRestingHeartRate(rhrNode);

        if (entity.Id == Guid.Empty || !dbContext.RestingHeartRateSummaries.Local.Any(x => x.Id == entity.Id))
        {
            if (dbContext.RestingHeartRateSummaries.All(x => x.Id != entity.Id))
            {
                dbContext.RestingHeartRateSummaries.Add(entity);
            }
        }
    }

    private void UpsertStress(string athleteId, DateOnly day, JsonObject? stressNode)
    {
        var entity = dbContext.StressSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.StressSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? new ImportedStressSummary
            {
                AthleteId = athleteId,
                Day = day
            };

        entity.StressScore = ReadInt(stressNode, "overallStressLevel", ReadInt(stressNode, "stressScore", entity.StressScore));

        if (entity.Id == Guid.Empty || !dbContext.StressSummaries.Local.Any(x => x.Id == entity.Id))
        {
            if (dbContext.StressSummaries.All(x => x.Id != entity.Id))
            {
                dbContext.StressSummaries.Add(entity);
            }
        }
    }

    private void UpsertBodyBattery(string athleteId, DateOnly day, JsonObject? bodyBatteryNode)
    {
        var entity = dbContext.BodyBatterySummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.BodyBatterySummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? new ImportedBodyBatterySummary
            {
                AthleteId = athleteId,
                Day = day
            };

        entity.BodyBattery = ReadInt(bodyBatteryNode, "chargedValue", ReadInt(bodyBatteryNode, "bodyBattery", entity.BodyBattery));
        entity.MinBodyBattery = ReadInt(bodyBatteryNode, "minBodyBattery", entity.MinBodyBattery);
        entity.MaxBodyBattery = ReadInt(bodyBatteryNode, "maxBodyBattery", entity.MaxBodyBattery);

        if (entity.Id == Guid.Empty || !dbContext.BodyBatterySummaries.Local.Any(x => x.Id == entity.Id))
        {
            if (dbContext.BodyBatterySummaries.All(x => x.Id != entity.Id))
            {
                dbContext.BodyBatterySummaries.Add(entity);
            }
        }
    }

    private void UpsertWellnessSummary(string athleteId, DateOnly day)
    {
        var sleep = dbContext.SleepSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.SleepSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day);
        var rhr = dbContext.RestingHeartRateSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.RestingHeartRateSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day);
        var stress = dbContext.StressSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.StressSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day);
        var bodyBattery = dbContext.BodyBatterySummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.BodyBatterySummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day);

        var summary = dbContext.WellnessSummaries.Local.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? dbContext.WellnessSummaries.FirstOrDefault(x => x.AthleteId == athleteId && x.Day == day)
            ?? new ImportedWellnessSummary
            {
                AthleteId = athleteId,
                Day = day
            };

        summary.SleepSeconds = sleep?.SleepSeconds ?? 0;
        summary.RestingHeartRate = rhr?.RestingHeartRate ?? 0;
        summary.StressScore = stress?.StressScore ?? 0;
        summary.BodyBattery = bodyBattery?.BodyBattery ?? 0;
        summary.ReadinessNoteScore = Math.Clamp((summary.BodyBattery + Math.Max(0, 100 - summary.StressScore) + (summary.SleepSeconds / 1800)) / 3, 0, 100);

        if (summary.Id == Guid.Empty || !dbContext.WellnessSummaries.Local.Any(x => x.Id == summary.Id))
        {
            if (dbContext.WellnessSummaries.All(x => x.Id != summary.Id))
            {
                dbContext.WellnessSummaries.Add(summary);
            }
        }
    }

    private static JsonObject BuildWorkoutPayload(PlannedWorkout workout)
    {
        var sport = workout.Sport.ToLowerInvariant() switch
        {
            "running" => new JsonObject { ["sportTypeId"] = 1, ["sportTypeKey"] = "running", ["displayOrder"] = 1 },
            "cycling" => new JsonObject { ["sportTypeId"] = 2, ["sportTypeKey"] = "cycling", ["displayOrder"] = 2 },
            "swimming" => new JsonObject { ["sportTypeId"] = 5, ["sportTypeKey"] = "swimming", ["displayOrder"] = 5 },
            _ => new JsonObject { ["sportTypeId"] = 1, ["sportTypeKey"] = "running", ["displayOrder"] = 1 }
        };

        return new JsonObject
        {
            ["workoutName"] = workout.Title,
            ["estimatedDurationInSecs"] = workout.DurationSeconds,
            ["sportType"] = sport.DeepClone(),
            ["workoutSegments"] = new JsonArray
            {
                new JsonObject
                {
                    ["segmentOrder"] = 1,
                    ["sportType"] = sport.DeepClone(),
                    ["workoutSteps"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "ExecutableStepDTO",
                            ["stepOrder"] = 1,
                            ["stepType"] = new JsonObject
                            {
                                ["stepTypeId"] = 3,
                                ["stepTypeKey"] = "interval",
                                ["displayOrder"] = 3
                            },
                            ["endCondition"] = new JsonObject
                            {
                                ["conditionTypeId"] = 2,
                                ["conditionTypeKey"] = "time",
                                ["displayOrder"] = 2,
                                ["displayable"] = true
                            },
                            ["endConditionValue"] = workout.DurationSeconds,
                            ["targetType"] = new JsonObject
                            {
                                ["workoutTargetTypeId"] = 1,
                                ["workoutTargetTypeKey"] = "no.target",
                                ["displayOrder"] = 1
                            },
                            ["description"] = workout.Notes,
                            ["strokeType"] = new JsonObject
                            {
                                ["strokeTypeId"] = 0,
                                ["displayOrder"] = 0
                            },
                            ["equipmentType"] = new JsonObject
                            {
                                ["equipmentTypeId"] = 0,
                                ["displayOrder"] = 0
                            }
                        }
                    }
                }
            }
        };
    }

    private async Task<GarminConnectorAccount> GetOrCreateAccountAsync(Guid userId, string email, bool isChinaAccount, CancellationToken cancellationToken)
    {
        var account = await dbContext.GarminConnectorAccounts.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);
        if (account is not null)
        {
            return account;
        }

        account = new GarminConnectorAccount
        {
            UserId = userId,
            ExternalAthleteId = string.Empty,
            Email = email,
            Domain = isChinaAccount ? options.ChinaDomain : options.Domain,
            IsChinaAccount = isChinaAccount,
            Status = "Disconnected",
            AuthState = "Disconnected"
        };

        dbContext.GarminConnectorAccounts.Add(account);
        await dbContext.SaveChangesAsync(cancellationToken);
        return account;
    }

    private async Task<GarminConnectorAccount> GetRequiredAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.GarminConnectorAccounts.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException($"Garmin connector account for user '{userId}' was not found.");
    }

    private async Task<GarminConnectorAccount> GetRequiredAccountForAthleteAsync(string athleteId, CancellationToken cancellationToken)
    {
        return await dbContext.GarminConnectorAccounts.FirstOrDefaultAsync(x => x.AthleteId == athleteId, cancellationToken)
            ?? throw new InvalidOperationException($"Garmin connector account for athlete '{athleteId}' was not found.");
    }

    private async Task ApplyAuthenticatedStateAsync(GarminConnectorAccount account, GarminLoginAttemptResult result, CancellationToken cancellationToken)
    {
        var authenticatedState = result.AuthenticatedState ?? throw new InvalidOperationException("Garmin authenticated state was missing.");
        var user = await dbContext.AppUsers.FirstOrDefaultAsync(x => x.UserId == account.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"User {account.UserId} was not found.");
        account.Domain = authenticatedState.Domain;
        account.OAuthConsumerKey = authenticatedState.OAuthConsumerKey;
        account.OAuthConsumerSecret = authenticatedState.OAuthConsumerSecret;
        account.OAuth1Token = authenticatedState.OAuth1Token;
        account.OAuth1TokenSecret = authenticatedState.OAuth1TokenSecret;
        account.MfaToken = authenticatedState.MfaToken;
        account.OAuth2AccessToken = authenticatedState.OAuth2AccessToken;
        account.OAuth2RefreshToken = authenticatedState.OAuth2RefreshToken;
        account.OAuth2TokenType = authenticatedState.OAuth2TokenType;
        account.OAuth2AccessTokenExpiresUtc = authenticatedState.OAuth2AccessTokenExpiresUtc;
        account.OAuth2RefreshTokenExpiresUtc = authenticatedState.OAuth2RefreshTokenExpiresUtc;
        account.DisplayName = ReadString(result.Profile, "displayName");
        account.FullName = ReadString(result.Profile, "fullName");
        account.ExternalAthleteId = ReadString(result.Profile, "profileId", account.ExternalAthleteId);
        account.MeasurementSystem = result.Settings?["userData"]?["measurementSystem"]?.GetValue<string>() ?? account.MeasurementSystem;
        account.AthleteId = await EnsureAthleteProfileAsync(user, result, cancellationToken);
        account.AuthState = "Authenticated";
        account.Status = "Connected";
        account.IsConnected = true;
        account.IsPaused = false;
        account.PendingMfaStateJson = string.Empty;
        account.MfaMethod = string.Empty;
        account.LastFailureCode = string.Empty;
        account.LastFailureMessage = string.Empty;
        account.UpdatedUtc = DateTimeOffset.UtcNow;
    }

    private async Task<string> EnsureAthleteProfileAsync(AppUser user, GarminLoginAttemptResult result, CancellationToken cancellationToken)
    {
        var athleteId = string.IsNullOrWhiteSpace(user.AthleteId) ? $"athlete-{user.UserId:N}" : user.AthleteId;
        var profile = await dbContext.AthleteProfiles.FirstOrDefaultAsync(x => x.AthleteId == athleteId, cancellationToken);
        var measurementSystem = result.Settings?["userData"]?["measurementSystem"]?.GetValue<string>() ?? "Metric";
        var timeZone = ReadString(result.Settings?["userData"] as JsonObject, "timeZone", "UTC");
        var location = ReadString(result.Profile, "location", string.Empty);

        if (profile is null)
        {
            profile = new AthleteProfile
            {
                AthleteId = athleteId,
                DisplayName = ReadString(result.Profile, "displayName", user.Email),
                PrimarySport = "Triathlon",
                Goal = "Build toward upcoming endurance goals with Garmin-linked analytics.",
                Location = location,
                Bio = string.Empty,
                Units = measurementSystem,
                TimeZone = string.IsNullOrWhiteSpace(timeZone) ? "UTC" : timeZone,
                GarminConnected = true
            };
            dbContext.AthleteProfiles.Add(profile);
        }
        else
        {
            profile.DisplayName = ReadString(result.Profile, "displayName", profile.DisplayName);
            profile.Location = location;
            profile.Units = measurementSystem;
            profile.TimeZone = string.IsNullOrWhiteSpace(timeZone) ? profile.TimeZone : timeZone;
            profile.GarminConnected = true;
            profile.UpdatedUtc = DateTimeOffset.UtcNow;
        }

        user.AthleteId = athleteId;
        user.UpdatedUtc = DateTimeOffset.UtcNow;

        await EnsureBootstrapAnalyticsAsync(athleteId, cancellationToken);
        await EnsureBootstrapPlanAsync(athleteId, cancellationToken);

        return athleteId;
    }

    private async Task EnsureBootstrapAnalyticsAsync(string athleteId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (await dbContext.AnalyticsSnapshots.AnyAsync(x => x.AthleteId == athleteId && x.Day == today, cancellationToken))
        {
            return;
        }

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
    }

    private async Task EnsureBootstrapPlanAsync(string athleteId, CancellationToken cancellationToken)
    {
        var weekStart = StartOfWeek(DateOnly.FromDateTime(DateTime.UtcNow));
        if (await dbContext.WeeklyPlans.AnyAsync(x => x.AthleteId == athleteId && x.WeekStart == weekStart && x.IsCurrent, cancellationToken))
        {
            return;
        }

        dbContext.WeeklyPlans.Add(new WeeklyPlan
        {
            AthleteId = athleteId,
            WeekStart = weekStart,
            Status = "Draft",
            Summary = "Imported Garmin data will shape the first generated plan.",
            PlannedLoad = 0,
            Version = 1,
            IsCurrent = true,
            Rationale = "Bootstrap plan placeholder after Garmin connection."
        });
    }

    private static void MarkFailure(GarminConnectorAccount account, string code, string message)
    {
        account.Status = "Failed";
        account.LastFailureCode = code;
        account.LastFailureMessage = message;
        account.UpdatedUtc = DateTimeOffset.UtcNow;
    }

    private static void MapActivitySummary(ImportedActivity activity, JsonObject summary)
    {
        activity.Sport = ReadActivitySport(summary);
        activity.ActivityType = ReadActivityType(summary, activity.ActivityType);
        activity.Title = ReadString(summary, "activityName", activity.Title);
        activity.StartedUtc = ReadDateTimeOffset(summary, "startTimeGMT", activity.StartedUtc);
        activity.StartedLocal = ReadNullableDateTimeOffset(summary, "startTimeLocal");
        activity.TimeZone = ReadString(summary["timeZoneUnitDTO"] as JsonObject, "unitKey", activity.TimeZone);
        activity.DurationSeconds = ReadInt(summary, "duration", activity.DurationSeconds);
        activity.MovingDurationSeconds = ReadNullableInt(summary, "movingDuration");
        activity.DistanceMeters = ReadDecimal(summary, "distance", activity.DistanceMeters);
        activity.Calories = ReadInt(summary, "calories", activity.Calories);
        activity.AverageHeartRate = ReadNullableDecimal(summary, "averageHR");
        activity.MaxHeartRate = ReadNullableDecimal(summary, "maxHR");
        activity.AveragePowerWatts = ReadNullableDecimal(summary, "averagePower");
        activity.MaxPowerWatts = ReadNullableDecimal(summary, "maxPower");
        activity.AveragePaceSecondsPerKilometer = ReadAveragePace(summary);
        activity.AverageSpeedMetersPerSecond = ReadNullableDecimal(summary, "averageSpeed");
        activity.AverageCadence = ReadNullableInt(summary, "averageRunCadence") ?? ReadNullableInt(summary, "averageBikeCadence");
        activity.ElevationGainMeters = ReadInt(summary, "elevationGain", activity.ElevationGainMeters);
        activity.WeatherSummary = ReadString(summary["weather"] as JsonObject, "temperature", activity.WeatherSummary);
        activity.SourceType = ReadString(summary, "sourceType", activity.SourceType);
        activity.DeviceName = ReadString(summary["metadataDTO"] as JsonObject, "deviceName", activity.DeviceName);
    }

    private static void MapActivityDetail(ImportedActivity activity, JsonObject? detailNode)
    {
        if (detailNode is null)
        {
            return;
        }

        activity.TrainingStressScore = ReadNullableDecimal(detailNode, "tss") ?? activity.TrainingStressScore;
        activity.ComplianceSummary = ReadString(detailNode, "complianceSummary", activity.ComplianceSummary);
        activity.DeviceName = ReadString(detailNode["metadataDTO"] as JsonObject, "deviceName", activity.DeviceName);
    }

    private static Dictionary<DateOnly, JsonObject> BuildBodyBatteryLookup(JsonNode? node)
    {
        var lookup = new Dictionary<DateOnly, JsonObject>();
        if (node is not JsonArray array)
        {
            return lookup;
        }

        foreach (var item in array.OfType<JsonObject>())
        {
            if (DateOnly.TryParse(ReadString(item, "calendarDate"), out var day))
            {
                lookup[day] = item;
            }
        }

        return lookup;
    }

    private static int ExtractRestingHeartRate(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            foreach (var item in array.OfType<JsonObject>())
            {
                var metricValue = ReadInt(item, "value", -1);
                if (metricValue >= 0)
                {
                    return metricValue;
                }
            }
        }

        if (node is JsonObject obj)
        {
            return ReadInt(obj, "value", 0);
        }

        return 0;
    }

    private static string ReadActivitySport(JsonObject? node)
    {
        var typeKey = ReadActivityType(node, string.Empty);
        if (!string.IsNullOrWhiteSpace(typeKey))
        {
            return typeKey;
        }

        var sportTypeId = ReadNullableInt(node, "sportTypeId");
        return sportTypeId switch
        {
            1 => "running",
            2 => "cycling",
            3 => "transition",
            4 => "fitness_equipment",
            5 => "swimming",
            6 => "walking",
            7 => "sedentary",
            8 => "all",
            9 => "other",
            10 => "hiking",
            11 => "multisport",
            _ => "unknown"
        };
    }

    private static string ReadActivityType(JsonObject? node, string fallback)
    {
        var fromDto = ReadString(node?["activityTypeDTO"] as JsonObject, "typeKey", string.Empty);
        if (!string.IsNullOrWhiteSpace(fromDto))
        {
            return fromDto;
        }

        var fromActivityType = ReadString(node?["activityType"] as JsonObject, "typeKey", string.Empty);
        if (!string.IsNullOrWhiteSpace(fromActivityType))
        {
            return fromActivityType;
        }

        return fallback;
    }

    private static string ReadString(JsonObject? node, string propertyName, string fallback = "")
    {
        var value = node?[propertyName];
        if (value is null)
        {
            return fallback;
        }

        if (value is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue<string>(out var stringValue))
            {
                return stringValue;
            }

            if (jsonValue.TryGetValue<int>(out var intValue))
            {
                return intValue.ToString(CultureInfo.InvariantCulture);
            }

            if (jsonValue.TryGetValue<long>(out var longValue))
            {
                return longValue.ToString(CultureInfo.InvariantCulture);
            }

            if (jsonValue.TryGetValue<double>(out var doubleValue))
            {
                return doubleValue.ToString(CultureInfo.InvariantCulture);
            }
        }

        return value.ToJsonString().Trim('"');
    }

    private static int ReadInt(JsonObject? node, string propertyName, int fallback)
    {
        var value = node?[propertyName];
        if (value is null)
        {
            return fallback;
        }

        if (value is JsonValue jsonValue && jsonValue.TryGetValue<int>(out var result))
        {
            return result;
        }

        if (value is JsonValue jsonValueDouble && jsonValueDouble.TryGetValue<double>(out var doubleResult))
        {
            return (int)Math.Round(doubleResult);
        }

        if (int.TryParse(value.ToJsonString().Trim('"'), out var parsed))
        {
            return parsed;
        }

        return fallback;
    }

    private static decimal ReadDecimal(JsonObject? node, string propertyName, decimal fallback)
    {
        var value = node?[propertyName];
        if (value is null)
        {
            return fallback;
        }

        if (value is JsonValue jsonValue && jsonValue.TryGetValue<decimal>(out var result))
        {
            return result;
        }

        if (value is JsonValue jsonValueDouble && jsonValueDouble.TryGetValue<double>(out var doubleResult))
        {
            return (decimal)doubleResult;
        }

        if (decimal.TryParse(value.ToJsonString().Trim('"'), out var parsed))
        {
            return parsed;
        }

        return fallback;
    }

    private static int? ReadNullableInt(JsonObject? node, string propertyName)
    {
        var value = node?[propertyName];
        if (value is null)
        {
            return null;
        }

        if (value is JsonValue jsonValue && jsonValue.TryGetValue<int>(out var result))
        {
            return result;
        }

        if (value is JsonValue jsonValueDouble && jsonValueDouble.TryGetValue<double>(out var doubleResult))
        {
            return (int)Math.Round(doubleResult);
        }

        if (int.TryParse(value.ToJsonString().Trim('"'), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static decimal? ReadNullableDecimal(JsonObject? node, string propertyName)
    {
        var value = node?[propertyName];
        if (value is null)
        {
            return null;
        }

        if (value is JsonValue jsonValue && jsonValue.TryGetValue<decimal>(out var result))
        {
            return result;
        }

        if (value is JsonValue jsonValueDouble && jsonValueDouble.TryGetValue<double>(out var doubleResult))
        {
            return (decimal)doubleResult;
        }

        if (decimal.TryParse(value.ToJsonString().Trim('"'), out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static DateTimeOffset ReadDateTimeOffset(JsonObject? node, string propertyName, DateTimeOffset fallback)
    {
        return ReadNullableDateTimeOffset(node, propertyName) ?? fallback;
    }

    private static DateTimeOffset? ReadNullableDateTimeOffset(JsonObject? node, string propertyName)
    {
        var value = node?[propertyName]?.GetValue<string>();
        if (DateTimeOffset.TryParse(value, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    private static decimal? ReadAveragePace(JsonObject? node)
    {
        var speed = ReadNullableDecimal(node, "averageSpeed");
        if (speed is null or <= 0)
        {
            return null;
        }

        return 1000m / speed.Value;
    }

    private static DateOnly StartOfWeek(DateOnly today)
    {
        var diff = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-diff);
    }
}

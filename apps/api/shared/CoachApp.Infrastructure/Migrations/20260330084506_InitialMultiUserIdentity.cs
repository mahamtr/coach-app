using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoachApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialMultiUserIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Activities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExternalId = table.Column<string>(type: "text", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Sport = table.Column<string>(type: "text", nullable: false),
                    ActivityType = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    StartedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StartedLocal = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    TimeZone = table.Column<string>(type: "text", nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                    MovingDurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    DistanceMeters = table.Column<decimal>(type: "numeric", nullable: false),
                    Calories = table.Column<int>(type: "integer", nullable: false),
                    TrainingStressScore = table.Column<decimal>(type: "numeric", nullable: true),
                    AverageHeartRate = table.Column<decimal>(type: "numeric", nullable: true),
                    MaxHeartRate = table.Column<decimal>(type: "numeric", nullable: true),
                    AveragePowerWatts = table.Column<decimal>(type: "numeric", nullable: true),
                    MaxPowerWatts = table.Column<decimal>(type: "numeric", nullable: true),
                    AveragePaceSecondsPerKilometer = table.Column<decimal>(type: "numeric", nullable: true),
                    AverageSpeedMetersPerSecond = table.Column<decimal>(type: "numeric", nullable: true),
                    AverageCadence = table.Column<int>(type: "integer", nullable: true),
                    ElevationGainMeters = table.Column<int>(type: "integer", nullable: false),
                    WeatherSummary = table.Column<string>(type: "text", nullable: false),
                    ComplianceSummary = table.Column<string>(type: "text", nullable: false),
                    PlannedWorkoutId = table.Column<string>(type: "text", nullable: true),
                    DeviceName = table.Column<string>(type: "text", nullable: false),
                    SourceType = table.Column<string>(type: "text", nullable: false),
                    Provenance = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    RawFileKey = table.Column<string>(type: "text", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityDeviceMetadata",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportedActivityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Manufacturer = table.Column<string>(type: "text", nullable: false),
                    Product = table.Column<string>(type: "text", nullable: false),
                    SoftwareVersion = table.Column<string>(type: "text", nullable: false),
                    DeviceId = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityDeviceMetadata", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportedActivityId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<string>(type: "text", nullable: false),
                    BlobKey = table.Column<string>(type: "text", nullable: false),
                    ContentType = table.Column<string>(type: "text", nullable: false),
                    Checksum = table.Column<string>(type: "text", nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false),
                    DownloadedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityFiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivityLaps",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportedActivityId = table.Column<Guid>(type: "uuid", nullable: false),
                    LapIndex = table.Column<int>(type: "integer", nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                    DistanceMeters = table.Column<decimal>(type: "numeric", nullable: false),
                    AverageHeartRate = table.Column<decimal>(type: "numeric", nullable: true),
                    AveragePowerWatts = table.Column<decimal>(type: "numeric", nullable: true),
                    AverageCadence = table.Column<int>(type: "integer", nullable: true),
                    ElevationGainMeters = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityLaps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActivitySplits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportedActivityId = table.Column<Guid>(type: "uuid", nullable: false),
                    SplitIndex = table.Column<int>(type: "integer", nullable: false),
                    SplitType = table.Column<string>(type: "text", nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                    DistanceMeters = table.Column<decimal>(type: "numeric", nullable: false),
                    AverageHeartRate = table.Column<decimal>(type: "numeric", nullable: true),
                    AveragePowerWatts = table.Column<decimal>(type: "numeric", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivitySplits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AnalyticsSnapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    PlannedLoad = table.Column<int>(type: "integer", nullable: false),
                    CompletedLoad = table.Column<int>(type: "integer", nullable: false),
                    Fitness = table.Column<int>(type: "integer", nullable: false),
                    Fatigue = table.Column<int>(type: "integer", nullable: false),
                    Form = table.Column<int>(type: "integer", nullable: false),
                    Readiness = table.Column<int>(type: "integer", nullable: false),
                    CompliancePercent = table.Column<decimal>(type: "numeric", nullable: false),
                    Provenance = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalyticsSnapshots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupabaseUserId = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    PasswordSalt = table.Column<string>(type: "text", nullable: false),
                    AuthProvider = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppUserSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "text", nullable: false),
                    ExpiresUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastUsedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUserSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AthleteEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    EventType = table.Column<string>(type: "text", nullable: false),
                    EventDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Priority = table.Column<string>(type: "text", nullable: false),
                    Location = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AthleteEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AthleteGoals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    GoalType = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AthleteGoals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AthleteNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    ParentType = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Provenance = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AthleteNotes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AthleteProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    PrimarySport = table.Column<string>(type: "text", nullable: false),
                    Goal = table.Column<string>(type: "text", nullable: false),
                    Location = table.Column<string>(type: "text", nullable: false),
                    Bio = table.Column<string>(type: "text", nullable: false),
                    Units = table.Column<string>(type: "text", nullable: false),
                    TimeZone = table.Column<string>(type: "text", nullable: false),
                    GarminConnected = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AthleteProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AvailabilityBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    DayOfWeek = table.Column<string>(type: "text", nullable: false),
                    WindowLabel = table.Column<string>(type: "text", nullable: false),
                    AvailableMinutes = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvailabilityBlocks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BodyBatterySummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    BodyBattery = table.Column<int>(type: "integer", nullable: false),
                    MinBodyBattery = table.Column<int>(type: "integer", nullable: false),
                    MaxBodyBattery = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BodyBatterySummaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ChatThreadId = table.Column<string>(type: "text", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    ReferenceType = table.Column<string>(type: "text", nullable: false),
                    ReferenceId = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChatThreads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatThreads", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConstraintNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Severity = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConstraintNotes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GarminConnectorAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    ExternalAthleteId = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Domain = table.Column<string>(type: "text", nullable: false),
                    IsChinaAccount = table.Column<bool>(type: "boolean", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    FullName = table.Column<string>(type: "text", nullable: false),
                    MeasurementSystem = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AuthState = table.Column<string>(type: "text", nullable: false),
                    IsConnected = table.Column<bool>(type: "boolean", nullable: false),
                    IsPaused = table.Column<bool>(type: "boolean", nullable: false),
                    CapabilitySummary = table.Column<string>(type: "text", nullable: false),
                    LastSuccessfulSyncUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastAttemptedSyncUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PausedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastFailureCode = table.Column<string>(type: "text", nullable: false),
                    LastFailureMessage = table.Column<string>(type: "text", nullable: false),
                    MfaMethod = table.Column<string>(type: "text", nullable: false),
                    PendingMfaStateJson = table.Column<string>(type: "text", nullable: false),
                    OAuthConsumerKey = table.Column<string>(type: "text", nullable: false),
                    OAuthConsumerSecret = table.Column<string>(type: "text", nullable: false),
                    OAuth1Token = table.Column<string>(type: "text", nullable: false),
                    OAuth1TokenSecret = table.Column<string>(type: "text", nullable: false),
                    MfaToken = table.Column<string>(type: "text", nullable: false),
                    OAuth2AccessToken = table.Column<string>(type: "text", nullable: false),
                    OAuth2RefreshToken = table.Column<string>(type: "text", nullable: false),
                    OAuth2TokenType = table.Column<string>(type: "text", nullable: false),
                    OAuth2AccessTokenExpiresUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OAuth2RefreshTokenExpiresUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GarminConnectorAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlannedWorkouts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    WeeklyPlanId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Sport = table.Column<string>(type: "text", nullable: false),
                    ScheduledUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: false),
                    PlannedLoad = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: false),
                    ZoneFocus = table.Column<string>(type: "text", nullable: false),
                    PublishingState = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlannedWorkouts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PublishingJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    TargetConnector = table.Column<string>(type: "text", nullable: false),
                    ArtifactType = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TargetId = table.Column<string>(type: "text", nullable: false),
                    ExternalArtifactId = table.Column<string>(type: "text", nullable: false),
                    ExternalScheduleId = table.Column<string>(type: "text", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastMessage = table.Column<string>(type: "text", nullable: false),
                    LastFailureCode = table.Column<string>(type: "text", nullable: false),
                    LastFailureMessage = table.Column<string>(type: "text", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublishingJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RestingHeartRateSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    RestingHeartRate = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestingHeartRateSummaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SleepSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    SleepStartUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SleepEndUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SleepSeconds = table.Column<int>(type: "integer", nullable: false),
                    DeepSleepSeconds = table.Column<int>(type: "integer", nullable: false),
                    LightSleepSeconds = table.Column<int>(type: "integer", nullable: false),
                    RemSleepSeconds = table.Column<int>(type: "integer", nullable: false),
                    AwakeSeconds = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SleepSummaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StressSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    StressScore = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StressSummaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SyncJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    ConnectorName = table.Column<string>(type: "text", nullable: false),
                    SyncType = table.Column<string>(type: "text", nullable: false),
                    Domain = table.Column<string>(type: "text", nullable: false),
                    WindowStartUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    WindowEndUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Cursor = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    LastError = table.Column<string>(type: "text", nullable: false),
                    StartedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WeeklyPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Summary = table.Column<string>(type: "text", nullable: false),
                    PlannedLoad = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    IsCurrent = table.Column<bool>(type: "boolean", nullable: false),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    Rationale = table.Column<string>(type: "text", nullable: false),
                    Provenance = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "WellnessSummaries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AthleteId = table.Column<string>(type: "text", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    SleepSeconds = table.Column<int>(type: "integer", nullable: false),
                    RestingHeartRate = table.Column<int>(type: "integer", nullable: false),
                    StressScore = table.Column<int>(type: "integer", nullable: false),
                    BodyBattery = table.Column<int>(type: "integer", nullable: false),
                    ReadinessNoteScore = table.Column<int>(type: "integer", nullable: false),
                    Provenance = table.Column<int>(type: "integer", nullable: false),
                    SourceSystem = table.Column<int>(type: "integer", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WellnessSummaries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_AthleteId_StartedUtc",
                table: "Activities",
                columns: new[] { "AthleteId", "StartedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_ExternalId",
                table: "Activities",
                column: "ExternalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityDeviceMetadata_ImportedActivityId",
                table: "ActivityDeviceMetadata",
                column: "ImportedActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityFiles_ImportedActivityId_IsPrimary",
                table: "ActivityFiles",
                columns: new[] { "ImportedActivityId", "IsPrimary" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLaps_ImportedActivityId_LapIndex",
                table: "ActivityLaps",
                columns: new[] { "ImportedActivityId", "LapIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivitySplits_ImportedActivityId_SplitIndex",
                table: "ActivitySplits",
                columns: new[] { "ImportedActivityId", "SplitIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnalyticsSnapshots_AthleteId_Day",
                table: "AnalyticsSnapshots",
                columns: new[] { "AthleteId", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Email",
                table: "AppUsers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_SupabaseUserId",
                table: "AppUsers",
                column: "SupabaseUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_UserId",
                table: "AppUsers",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUserSessions_TokenHash",
                table: "AppUserSessions",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppUserSessions_UserId_ExpiresUtc",
                table: "AppUserSessions",
                columns: new[] { "UserId", "ExpiresUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AthleteEvents_AthleteId_EventDate",
                table: "AthleteEvents",
                columns: new[] { "AthleteId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AthleteGoals_AthleteId",
                table: "AthleteGoals",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_AthleteNotes_ParentType_ParentId",
                table: "AthleteNotes",
                columns: new[] { "ParentType", "ParentId" });

            migrationBuilder.CreateIndex(
                name: "IX_AthleteProfiles_AthleteId",
                table: "AthleteProfiles",
                column: "AthleteId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AvailabilityBlocks_AthleteId",
                table: "AvailabilityBlocks",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_BodyBatterySummaries_AthleteId_Day",
                table: "BodyBatterySummaries",
                columns: new[] { "AthleteId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ChatThreadId",
                table: "ChatMessages",
                column: "ChatThreadId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatThreads_AthleteId",
                table: "ChatThreads",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_ConstraintNotes_AthleteId",
                table: "ConstraintNotes",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_GarminConnectorAccounts_AthleteId",
                table: "GarminConnectorAccounts",
                column: "AthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_GarminConnectorAccounts_ExternalAthleteId",
                table: "GarminConnectorAccounts",
                column: "ExternalAthleteId");

            migrationBuilder.CreateIndex(
                name: "IX_GarminConnectorAccounts_UserId",
                table: "GarminConnectorAccounts",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlannedWorkouts_AthleteId_ScheduledUtc",
                table: "PlannedWorkouts",
                columns: new[] { "AthleteId", "ScheduledUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PublishingJobs_AthleteId_TargetId",
                table: "PublishingJobs",
                columns: new[] { "AthleteId", "TargetId" });

            migrationBuilder.CreateIndex(
                name: "IX_RestingHeartRateSummaries_AthleteId_Day",
                table: "RestingHeartRateSummaries",
                columns: new[] { "AthleteId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SleepSummaries_AthleteId_Day",
                table: "SleepSummaries",
                columns: new[] { "AthleteId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StressSummaries_AthleteId_Day",
                table: "StressSummaries",
                columns: new[] { "AthleteId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SyncJobs_AthleteId_ConnectorName_SyncType_CreatedUtc",
                table: "SyncJobs",
                columns: new[] { "AthleteId", "ConnectorName", "SyncType", "CreatedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WeeklyPlans_AthleteId_WeekStart",
                table: "WeeklyPlans",
                columns: new[] { "AthleteId", "WeekStart" });

            migrationBuilder.CreateIndex(
                name: "IX_WellnessSummaries_AthleteId_Day",
                table: "WellnessSummaries",
                columns: new[] { "AthleteId", "Day" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Activities");

            migrationBuilder.DropTable(
                name: "ActivityDeviceMetadata");

            migrationBuilder.DropTable(
                name: "ActivityFiles");

            migrationBuilder.DropTable(
                name: "ActivityLaps");

            migrationBuilder.DropTable(
                name: "ActivitySplits");

            migrationBuilder.DropTable(
                name: "AnalyticsSnapshots");

            migrationBuilder.DropTable(
                name: "AppUsers");

            migrationBuilder.DropTable(
                name: "AppUserSessions");

            migrationBuilder.DropTable(
                name: "AthleteEvents");

            migrationBuilder.DropTable(
                name: "AthleteGoals");

            migrationBuilder.DropTable(
                name: "AthleteNotes");

            migrationBuilder.DropTable(
                name: "AthleteProfiles");

            migrationBuilder.DropTable(
                name: "AvailabilityBlocks");

            migrationBuilder.DropTable(
                name: "BodyBatterySummaries");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "ChatThreads");

            migrationBuilder.DropTable(
                name: "ConstraintNotes");

            migrationBuilder.DropTable(
                name: "GarminConnectorAccounts");

            migrationBuilder.DropTable(
                name: "PlannedWorkouts");

            migrationBuilder.DropTable(
                name: "PublishingJobs");

            migrationBuilder.DropTable(
                name: "RestingHeartRateSummaries");

            migrationBuilder.DropTable(
                name: "SleepSummaries");

            migrationBuilder.DropTable(
                name: "StressSummaries");

            migrationBuilder.DropTable(
                name: "SyncJobs");

            migrationBuilder.DropTable(
                name: "WeeklyPlans");

            migrationBuilder.DropTable(
                name: "WellnessSummaries");
        }
    }
}

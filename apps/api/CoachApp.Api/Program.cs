using CoachApp.Api.Features.Activities;
using CoachApp.Api.Features.Analytics;
using CoachApp.Api.Features.Auth;
using CoachApp.Api.Features.Availability;
using CoachApp.Api.Features.Calendar;
using CoachApp.Api.Features.Chat;
using CoachApp.Api.Features.Config;
using CoachApp.Api.Features.Connectors;
using CoachApp.Api.Features.Dashboard;
using CoachApp.Api.Features.GoalsEvents;
using CoachApp.Api.Features.Planning;
using CoachApp.Api.Features.Profile;
using CoachApp.Api.Features.Workouts;
using CoachApp.Infrastructure;
using CoachApp.Infrastructure.Garmin;
using CoachApp.Modules.AI;
using CoachApp.Modules.AI.Application.Chat;
using CoachApp.Modules.AI.Application.Services;
using CoachApp.Modules.Activities;
using CoachApp.Modules.Activities.Application.ActivityDetails;
using CoachApp.Modules.Analytics;
using CoachApp.Modules.Analytics.Application.Queries.GetDashboard;
using CoachApp.Modules.Analytics.Application.Summary;
using CoachApp.Modules.Connectors.Application.ConnectorStatus;
using CoachApp.Modules.Identity.Application.Profile;
using CoachApp.Modules.Planning.Application.Availability;
using CoachApp.Modules.Planning.Application.Calendar;
using CoachApp.Modules.Planning;
using CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;
using CoachApp.Modules.Planning.Application.GoalsEvents;
using CoachApp.Modules.Planning.Application.Plans;
using CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;
using CoachApp.Modules.Planning.Application.Workouts;
using CoachApp.Modules.Publishing;
using Hangfire;
using Hangfire.PostgreSql;
using MediatR;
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

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddHangfire(config =>
        config.UsePostgreSqlStorage(storage => storage.UseNpgsqlConnection(connectionString)));
    builder.Services.AddHangfireServer(options =>
    {
        if (builder.Environment.IsDevelopment())
        {
            options.WorkerCount = 2;
        }
    });
}

builder.Services.AddScoped<SeedDataService>();
builder.Services.AddCoachAppPersistence();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<DeterministicChatReplyService>();
builder.Services.AddScoped<GarminBackgroundJobs>();
builder.Services.AddMediatR(config => config.RegisterServicesFromAssemblies(
    typeof(GetActivityDetailQuery).Assembly,
    typeof(ListChatThreadsQuery).Assembly,
    typeof(GetDashboardQuery).Assembly,
    typeof(GetAnalyticsSnapshotsQuery).Assembly,
    typeof(GetConnectorsQuery).Assembly,
    typeof(GetProfileQuery).Assembly,
    typeof(GetCalendarWeekQuery).Assembly,
    typeof(GetPlanningWeekQuery).Assembly,
    typeof(GetAvailabilityQuery).Assembly,
    typeof(GetGoalsEventsQuery).Assembly,
    typeof(GetWorkoutDetailQuery).Assembly,
    typeof(RegenerateWeeklyPlanCommand).Assembly,
    typeof(ApproveWeeklyPlanCommand).Assembly));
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
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (!app.Environment.IsEnvironment("Testing"))
    {
        await dbContext.Database.MigrateAsync();
    }

    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataService>();
    await seeder.SeedAsync();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    var recurringJobs = app.Services.GetRequiredService<IRecurringJobManager>();
    recurringJobs.AddOrUpdate<GarminBackgroundJobs>(
        "garmin-incremental-all-users",
        job => job.RunIncrementalAllUsersSync(CancellationToken.None),
        "0 * * * *");
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ui");

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "coachapp-api",
    utc = DateTimeOffset.UtcNow
}));

app.MapAuthEndpoints();
app.MapDashboardEndpoints();
app.MapCalendarEndpoints();
app.MapWorkoutEndpoints();
app.MapActivityEndpoints();
app.MapAnalyticsEndpoints();
app.MapPlanningEndpoints();
app.MapChatEndpoints();
app.MapGoalsEventsEndpoints();
app.MapAvailabilityEndpoints();
app.MapConnectorsEndpoints();
app.MapProfileEndpoints();
app.MapConfigEndpoints();

app.UseHttpsRedirection();
if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHangfireDashboard("/jobs");
}

app.Run();

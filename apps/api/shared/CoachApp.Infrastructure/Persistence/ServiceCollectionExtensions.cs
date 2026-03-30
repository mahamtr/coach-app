using CoachApp.Infrastructure.Persistence;
using CoachApp.Modules.Analytics.Application.Repositories;
using CoachApp.Modules.AI.Application.Repositories;
using CoachApp.Modules.Activities.Application.Repositories;
using CoachApp.Modules.Connectors.Application.Repositories;
using CoachApp.Modules.Connectors.Application.Services;
using CoachApp.Modules.Identity.Application.Repositories;
using CoachApp.Modules.Ingestion.Application.Repositories;
using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.Modules.Publishing.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using Microsoft.Extensions.DependencyInjection;
using CoachApp.Infrastructure.Garmin;

namespace CoachApp.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCoachAppPersistence(this IServiceCollection services)
    {
        services.AddScoped(typeof(IGenericRepository<,>), typeof(EfRepository<,>));
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IAthleteProfileRepository, AthleteProfileRepository>();
        services.AddScoped<IAthleteAnalyticsSnapshotRepository, AthleteAnalyticsSnapshotRepository>();
        services.AddScoped<ISyncJobRepository, SyncJobRepository>();
        services.AddScoped<IImportedActivityRepository, ImportedActivityRepository>();
        services.AddScoped<IAthleteNoteRepository, AthleteNoteRepository>();
        services.AddScoped<IChatThreadRepository, ChatThreadRepository>();
        services.AddScoped<IChatMessageRepository, ChatMessageRepository>();
        services.AddScoped<IGarminConnectorAccountRepository, GarminConnectorAccountRepository>();
        services.AddScoped<IWeeklyPlanRepository, WeeklyPlanRepository>();
        services.AddScoped<IPlannedWorkoutRepository, PlannedWorkoutRepository>();
        services.AddScoped<IAthleteGoalRepository, AthleteGoalRepository>();
        services.AddScoped<IAthleteEventRepository, AthleteEventRepository>();
        services.AddScoped<IAvailabilityBlockRepository, AvailabilityBlockRepository>();
        services.AddScoped<IConstraintNoteRepository, ConstraintNoteRepository>();
        services.AddScoped<IPublishingJobRepository, PublishingJobRepository>();
        services.AddScoped<IGarminConnectorService, GarminConnectorService>();

        return services;
    }
}

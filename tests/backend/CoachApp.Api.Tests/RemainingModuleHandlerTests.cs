using CoachApp.Infrastructure.Persistence;
using CoachApp.Modules.AI.Application.Chat;
using CoachApp.Modules.AI.Application.Services;
using CoachApp.Modules.Activities.Application.ActivityDetails;
using CoachApp.Modules.Analytics.Application.Repositories;
using CoachApp.Modules.Connectors.Application.ConnectorStatus;
using CoachApp.Modules.Ingestion.Application.Repositories;
using CoachApp.Modules.Identity.Application.Profile;
using CoachApp.Modules.Planning.Application.Calendar;
using FluentAssertions;
using Xunit;

namespace CoachApp.Api.Tests;

public sealed class RemainingModuleHandlerTests
{
    [Fact]
    public async Task GetCalendarWeek_ReturnsSevenDaysAndCompletedSessions()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new GetCalendarWeekQueryHandler(
            new WeeklyPlanRepository(dbContext),
            new PlannedWorkoutRepository(dbContext),
            new ImportedActivityRepository(dbContext),
            new AthleteEventRepository(dbContext),
            new AvailabilityBlockRepository(dbContext));

        var result = await handler.Handle(new GetCalendarWeekQuery("athlete-demo", null), CancellationToken.None);

        result.Days.Should().HaveCount(7);
        result.TotalCompletedSessions.Should().Be(3);
        result.TotalPlannedLoad.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetActivityDetail_ReturnsSeededNotes()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var activityId = dbContext.Activities.First().Id;
        var handler = new GetActivityDetailQueryHandler(
            new ImportedActivityRepository(dbContext),
            new AthleteNoteRepository(dbContext));

        var result = await handler.Handle(new GetActivityDetailQuery(activityId), CancellationToken.None);

        result.Id.Should().Be(activityId);
        result.Notes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateChatMessage_AddsAssistantReplyAndUpdatesThread()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var threadId = dbContext.ChatThreads.First().Id;
        var handler = new CreateChatMessageCommandHandler(
            new ChatThreadRepository(dbContext),
            new ChatMessageRepository(dbContext),
            new AthleteAnalyticsSnapshotRepository(dbContext),
            new DeterministicChatReplyService(),
            new EfUnitOfWork(dbContext));

        var result = await handler.Handle(new CreateChatMessageCommand(threadId, "athlete-demo", "Why is my readiness low?"), CancellationToken.None);

        result.Content.Should().Contain("Readiness");
        dbContext.ChatMessages.Count(x => x.ChatThreadId == threadId.ToString()).Should().Be(4);
    }

    [Fact]
    public async Task GetConnectors_ReturnsConnectorAndPublishingStatus()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new GetConnectorsQueryHandler(
            new GarminConnectorAccountRepository(dbContext),
            new SyncJobRepository(dbContext),
            new PublishingJobRepository(dbContext));

        var result = await handler.Handle(new GetConnectorsQuery("athlete-demo"), CancellationToken.None);

        result.Connectors.Should().ContainSingle();
        result.Publishing.Should().HaveCount(2);
    }

    [Fact]
    public async Task UpdateProfile_PersistsProfileChanges()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new UpdateProfileCommandHandler(
            new AthleteProfileRepository(dbContext),
            new EfUnitOfWork(dbContext));

        var result = await handler.Handle(
            new UpdateProfileCommand("athlete-demo", "Taylor", "New goal", "Updated bio", "Imperial"),
            CancellationToken.None);

        result.DisplayName.Should().Be("Taylor");
        dbContext.AthleteProfiles.Single().Units.Should().Be("Imperial");
    }
}

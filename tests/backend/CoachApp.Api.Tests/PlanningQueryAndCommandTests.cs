using CoachApp.Infrastructure.Persistence;
using CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;
using CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;
using CoachApp.Modules.Publishing;
using CoachApp.SharedKernel.Persistence;
using FluentAssertions;
using Xunit;

namespace CoachApp.Api.Tests;

public sealed class PlanningQueryAndCommandTests
{
    private const string AthleteId = "athlete-demo";

    [Fact]
    public async Task GetPlanningWeek_ReturnsCurrentPlanVersionsAndWorkouts()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new GetPlanningWeekQueryHandler(
            new WeeklyPlanRepository(dbContext),
            new PlannedWorkoutRepository(dbContext));

        var result = await handler.Handle(new GetPlanningWeekQuery(AthleteId), CancellationToken.None);

        result.Current.Version.Should().Be(2);
        result.Current.IsApproved.Should().BeFalse();
        result.Versions.Should().HaveCount(2);
        result.Workouts.Should().HaveCount(7);
        result.Workouts.Should().BeInAscendingOrder(x => x.ScheduledUtc);
    }

    [Fact]
    public async Task ApproveWeeklyPlan_UpdatesCurrentPlanAndQueuesPublishingJob()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new ApproveWeeklyPlanCommandHandler(
            new WeeklyPlanRepository(dbContext),
            new EfRepository<PublishingJob, Guid>(dbContext),
            new EfUnitOfWork(dbContext));

        var result = await handler.Handle(new ApproveWeeklyPlanCommand(AthleteId), CancellationToken.None);

        result.Status.Should().Be("Approved");
        result.IsApproved.Should().BeTrue();

        var current = await new WeeklyPlanRepository(dbContext).GetCurrentForAthleteAsync(AthleteId, CancellationToken.None);
        current.Status.Should().Be("Approved");
        current.IsApproved.Should().BeTrue();

        dbContext.PublishingJobs.Should().Contain(x =>
            x.TargetId == current.Id.ToString() &&
            x.ArtifactType == "Plan" &&
            x.LastMessage == "Approved plan queued for Garmin workout publishing.");
    }
}

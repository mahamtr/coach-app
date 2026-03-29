using CoachApp.Infrastructure.Persistence;
using FluentAssertions;
using Xunit;

namespace CoachApp.Api.Tests;

public sealed class PlanningRepositoryTests
{
    [Fact]
    public async Task WeeklyPlanRepository_ReturnsCurrentPlanForAthlete()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var repository = new WeeklyPlanRepository(dbContext);

        var current = await repository.GetCurrentForAthleteAsync("athlete-demo", CancellationToken.None);

        current.Version.Should().Be(2);
        current.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public async Task PlannedWorkoutRepository_ReturnsUpcomingWorkoutsForPlan()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var weeklyPlanRepository = new WeeklyPlanRepository(dbContext);
        var repository = new PlannedWorkoutRepository(dbContext);
        var current = await weeklyPlanRepository.GetCurrentForAthleteAsync("athlete-demo", CancellationToken.None);

        var workouts = await repository.ListUpcomingForWeeklyPlanAsync("athlete-demo", current.Id.ToString(), 4, CancellationToken.None);

        workouts.Should().HaveCount(4);
        workouts.Should().BeInAscendingOrder(x => x.ScheduledUtc);
        workouts.Select(x => x.Title).Should().Contain("Bike threshold intervals");
    }
}

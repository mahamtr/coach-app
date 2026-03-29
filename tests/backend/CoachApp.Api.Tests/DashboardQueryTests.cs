using CoachApp.Infrastructure.Persistence;
using CoachApp.Modules.Analytics.Application.Queries.GetDashboard;
using FluentAssertions;
using Xunit;

namespace CoachApp.Api.Tests;

public sealed class DashboardQueryTests
{
    [Fact]
    public async Task Handle_ReturnsSeededDashboardShape()
    {
        await using var dbContext = await TestDatabaseFactory.CreateSeededDbContextAsync();
        var handler = new GetDashboardQueryHandler(
            new AthleteProfileRepository(dbContext),
            new AthleteAnalyticsSnapshotRepository(dbContext),
            new GarminConnectorAccountRepository(dbContext),
            new WeeklyPlanRepository(dbContext),
            new PlannedWorkoutRepository(dbContext));

        var result = await handler.Handle(new GetDashboardQuery("athlete-demo"), CancellationToken.None);

        result.Athlete.DisplayName.Should().Be("Alex Thompson");
        result.Athlete.PrimarySport.Should().Be("Triathlon");
        result.Connector.Connector.Should().Be("Garmin");
        result.Plan.Version.Should().Be(2);
        result.Plan.IsApproved.Should().BeFalse();
        result.Metrics.Should().HaveCount(4);
        result.Metrics.Select(x => x.Key).Should().Contain(["plannedLoad", "readiness", "fitness", "compliance"]);
        result.Upcoming.Should().HaveCount(4);
        result.Upcoming.Should().BeInAscendingOrder(x => x.ScheduledUtc);
    }
}

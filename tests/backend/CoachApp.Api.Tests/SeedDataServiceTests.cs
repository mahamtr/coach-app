using CoachApp.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace CoachApp.Api.Tests;

public sealed class SeedDataServiceTests
{
    [Fact]
    public async Task SeedAsync_PopulatesFullDemoScaffold()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var service = new SeedDataService(
            dbContext,
            Options.Create(new SeedOptions { Enabled = true, ResetDatabaseOnStartup = false }));

        await service.SeedAsync();

        dbContext.Activities.Should().HaveCount(3);
        dbContext.WellnessSummaries.Should().HaveCount(14);
        dbContext.AnalyticsSnapshots.Should().HaveCount(14);
        dbContext.WeeklyPlans.Should().HaveCount(2);
        dbContext.PlannedWorkouts.Should().HaveCount(7);
        dbContext.GarminConnectorAccounts.Should().ContainSingle();
        dbContext.AppUsers.Should().ContainSingle();
        dbContext.AthleteProfiles.Should().ContainSingle();
        dbContext.AthleteGoals.Should().HaveCount(2);
        dbContext.AthleteEvents.Should().HaveCount(2);
        dbContext.AvailabilityBlocks.Should().HaveCount(7);
        dbContext.ConstraintNotes.Should().HaveCount(3);
        dbContext.AthleteNotes.Should().HaveCount(2);
        dbContext.ChatThreads.Should().ContainSingle();
        dbContext.ChatMessages.Should().HaveCount(2);
        dbContext.PublishingJobs.Should().HaveCount(2);
        dbContext.PlannedWorkouts.Should().OnlyContain(x => x.WeeklyPlanId != null);
        dbContext.Activities.Should().OnlyContain(x => !string.IsNullOrWhiteSpace(x.PlannedWorkoutId));
    }

    [Fact]
    public async Task SeedAsync_DoesNotDuplicateData_WhenResetIsDisabled()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var service = new SeedDataService(
            dbContext,
            Options.Create(new SeedOptions { Enabled = true, ResetDatabaseOnStartup = false }));

        await service.SeedAsync();
        await service.SeedAsync();

        dbContext.AthleteProfiles.Should().ContainSingle();
        dbContext.WeeklyPlans.Should().HaveCount(2);
        dbContext.PlannedWorkouts.Should().HaveCount(7);
        dbContext.ChatMessages.Should().HaveCount(2);
    }
}

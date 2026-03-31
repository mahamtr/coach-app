using CoachApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoachApp.Api.Tests;

internal static class TestDatabaseFactory
{
    public static async Task<AppDbContext> CreateSeededDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var seeder = new SeedDataService(
            dbContext,
            Options.Create(new SeedOptions { Enabled = true, ResetDatabaseOnStartup = false }));

        await seeder.SeedAsync();
        return dbContext;
    }
}

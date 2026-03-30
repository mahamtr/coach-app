using CoachApp.Modules.Connectors.Application.Services;

namespace CoachApp.Infrastructure.Garmin;

public sealed class GarminBackgroundJobs(IGarminConnectorService garminConnectorService)
{
    private const string DemoAthleteId = "athlete-demo";

    public Task RunIncrementalDemoAthleteSync(CancellationToken cancellationToken = default)
    {
        return garminConnectorService.RunIncrementalSyncAsync(DemoAthleteId, cancellationToken);
    }
}

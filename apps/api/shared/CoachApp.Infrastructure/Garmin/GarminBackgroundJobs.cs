using CoachApp.Modules.Connectors.Application.Services;

namespace CoachApp.Infrastructure.Garmin;

public sealed class GarminBackgroundJobs(IGarminConnectorService garminConnectorService)
{
    public Task RunIncrementalAllUsersSync(CancellationToken cancellationToken = default)
    {
        return garminConnectorService.RunIncrementalForAllUsersAsync(cancellationToken);
    }
}

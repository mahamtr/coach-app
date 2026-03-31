using CoachApp.Modules.Activities.Application.Repositories;
using MediatR;

namespace CoachApp.Modules.Activities.Application.ActivityDetails;

public sealed record GetActivityDetailQuery(Guid ActivityId, string AthleteId) : IRequest<ActivityDetailResult>;

public sealed record ActivityDetailResult(
    Guid Id,
    string Title,
    string Sport,
    DateTimeOffset StartedUtc,
    int DurationSeconds,
    decimal DistanceMeters,
    decimal? TrainingStressScore,
    decimal? AverageHeartRate,
    decimal? AveragePowerWatts,
    decimal? AveragePaceSecondsPerKilometer,
    int? AverageCadence,
    int ElevationGainMeters,
    string WeatherSummary,
    string ComplianceSummary,
    string? PlannedWorkoutId,
    IReadOnlyList<ActivityNoteResult> Notes);

public sealed record ActivityNoteResult(Guid Id, string Content, string Provenance);

public sealed class GetActivityDetailQueryHandler(
    IImportedActivityRepository importedActivityRepository,
    IAthleteNoteRepository athleteNoteRepository) : IRequestHandler<GetActivityDetailQuery, ActivityDetailResult>
{
    public async Task<ActivityDetailResult> Handle(GetActivityDetailQuery request, CancellationToken cancellationToken)
    {
        var activity = await importedActivityRepository.GetByIdAsync(request.ActivityId, cancellationToken)
            ?? throw new InvalidOperationException($"Activity {request.ActivityId} was not found.");
        if (activity.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Activity {request.ActivityId} was not found.");
        }
        var notes = await athleteNoteRepository.ListForParentAsync("Activity", request.ActivityId.ToString(), cancellationToken);

        return new ActivityDetailResult(
            activity.Id,
            activity.Title,
            activity.Sport,
            activity.StartedUtc,
            activity.DurationSeconds,
            activity.DistanceMeters,
            activity.TrainingStressScore,
            activity.AverageHeartRate,
            activity.AveragePowerWatts,
            activity.AveragePaceSecondsPerKilometer,
            activity.AverageCadence,
            activity.ElevationGainMeters,
            activity.WeatherSummary,
            activity.ComplianceSummary,
            activity.PlannedWorkoutId,
            notes.Select(x => new ActivityNoteResult(x.Id, x.Content, x.Provenance.ToString())).ToList());
    }
}

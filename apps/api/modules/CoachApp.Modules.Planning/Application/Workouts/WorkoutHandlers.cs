using CoachApp.Modules.Activities.Application.Repositories;
using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.Modules.Publishing;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Workouts;

public sealed record GetWorkoutDetailQuery(Guid WorkoutId, string AthleteId) : IRequest<WorkoutDetailResult>;

public sealed record WorkoutDetailResult(
    Guid Id,
    string Title,
    string Sport,
    string Status,
    DateTimeOffset ScheduledUtc,
    int DurationSeconds,
    int PlannedLoad,
    string ZoneFocus,
    string Brief,
    string PublishingState,
    IReadOnlyList<WorkoutNoteResult> Notes);

public sealed record WorkoutNoteResult(Guid Id, string Content, string Provenance);

public sealed class GetWorkoutDetailQueryHandler(
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IAthleteNoteRepository athleteNoteRepository) : IRequestHandler<GetWorkoutDetailQuery, WorkoutDetailResult>
{
    public async Task<WorkoutDetailResult> Handle(GetWorkoutDetailQuery request, CancellationToken cancellationToken)
    {
        var workout = await plannedWorkoutRepository.GetByIdAsync(request.WorkoutId, cancellationToken)
            ?? throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        if (workout.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        }
        var notes = await athleteNoteRepository.ListForParentAsync("Workout", request.WorkoutId.ToString(), cancellationToken);

        return new WorkoutDetailResult(
            workout.Id,
            workout.Title,
            workout.Sport,
            workout.Status,
            workout.ScheduledUtc,
            workout.DurationSeconds,
            workout.PlannedLoad,
            workout.ZoneFocus,
            workout.Notes,
            workout.PublishingState,
            notes.Select(x => new WorkoutNoteResult(x.Id, x.Content, x.Provenance.ToString())).ToList());
    }
}

public sealed record MoveWorkoutCommand(Guid WorkoutId, string AthleteId, string TargetDate) : IRequest<MoveWorkoutResult>;

public sealed record MoveWorkoutResult(Guid Id, DateTimeOffset ScheduledUtc);

public sealed class MoveWorkoutCommandHandler(
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<MoveWorkoutCommand, MoveWorkoutResult>
{
    public async Task<MoveWorkoutResult> Handle(MoveWorkoutCommand request, CancellationToken cancellationToken)
    {
        var workout = await plannedWorkoutRepository.GetByIdAsync(request.WorkoutId, cancellationToken)
            ?? throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        if (workout.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        }
        var newDate = DateOnly.Parse(request.TargetDate);
        workout.ScheduledUtc = newDate.ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromHours(6)), DateTimeKind.Utc);
        workout.UpdatedUtc = DateTimeOffset.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new MoveWorkoutResult(workout.Id, workout.ScheduledUtc);
    }
}

public sealed record PublishWorkoutCommand(Guid WorkoutId, string AthleteId) : IRequest<PublishWorkoutResult>;

public sealed record PublishWorkoutResult(Guid Id, string PublishingState);

public sealed class PublishWorkoutCommandHandler(
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IGenericRepository<PublishingJob, Guid> publishingJobRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<PublishWorkoutCommand, PublishWorkoutResult>
{
    public async Task<PublishWorkoutResult> Handle(PublishWorkoutCommand request, CancellationToken cancellationToken)
    {
        var workout = await plannedWorkoutRepository.GetByIdAsync(request.WorkoutId, cancellationToken)
            ?? throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        if (workout.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Workout {request.WorkoutId} was not found.");
        }
        workout.PublishingState = "Queued";
        workout.UpdatedUtc = DateTimeOffset.UtcNow;

        await publishingJobRepository.AddAsync(new PublishingJob
        {
            AthleteId = request.AthleteId,
            TargetConnector = "Garmin",
            ArtifactType = "Workout",
            TargetId = request.WorkoutId.ToString(),
            Status = "Queued",
            AttemptCount = 0,
            LastMessage = "Workout queued for Garmin publishing."
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new PublishWorkoutResult(workout.Id, workout.PublishingState);
    }
}

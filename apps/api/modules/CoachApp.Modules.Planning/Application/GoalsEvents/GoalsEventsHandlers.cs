using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Planning.Application.GoalsEvents;

public sealed record GetGoalsEventsQuery(string AthleteId) : IRequest<GoalsEventsResult>;

public sealed record GoalsEventsResult(
    IReadOnlyList<GoalResult> Goals,
    IReadOnlyList<EventResult> Events);

public sealed record GoalResult(Guid Id, string Title, string GoalType, string Status, string Summary);

public sealed record EventResult(Guid Id, string Title, string EventType, string EventDate, string Priority, string Location, string Notes);

public sealed class GetGoalsEventsQueryHandler(
    IAthleteGoalRepository athleteGoalRepository,
    IAthleteEventRepository athleteEventRepository) : IRequestHandler<GetGoalsEventsQuery, GoalsEventsResult>
{
    public async Task<GoalsEventsResult> Handle(GetGoalsEventsQuery request, CancellationToken cancellationToken)
    {
        var goals = await athleteGoalRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var events = await athleteEventRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);

        return new GoalsEventsResult(
            goals.Select(x => new GoalResult(x.Id, x.Title, x.GoalType, x.Status, x.Summary)).ToList(),
            events.Select(x => new EventResult(x.Id, x.Title, x.EventType, x.EventDate.ToString("yyyy-MM-dd"), x.Priority, x.Location, x.Location)).ToList());
    }
}

public sealed record CreateGoalCommand(string AthleteId, string Title, string GoalType, string Status, string Summary) : IRequest<GoalResult>;

public sealed class CreateGoalCommandHandler(
    IAthleteGoalRepository athleteGoalRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateGoalCommand, GoalResult>
{
    public async Task<GoalResult> Handle(CreateGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = new AthleteGoal
        {
            AthleteId = request.AthleteId,
            Title = request.Title,
            GoalType = request.GoalType,
            Status = request.Status,
            Summary = request.Summary
        };
        await athleteGoalRepository.AddAsync(goal, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new GoalResult(goal.Id, goal.Title, goal.GoalType, goal.Status, goal.Summary);
    }
}

public sealed record UpdateGoalCommand(Guid GoalId, string AthleteId, string Title, string GoalType, string Status, string Summary) : IRequest<GoalResult>;

public sealed class UpdateGoalCommandHandler(
    IAthleteGoalRepository athleteGoalRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateGoalCommand, GoalResult>
{
    public async Task<GoalResult> Handle(UpdateGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await athleteGoalRepository.GetByIdAsync(request.GoalId, cancellationToken)
            ?? throw new InvalidOperationException($"Goal {request.GoalId} was not found.");
        if (goal.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Goal {request.GoalId} was not found.");
        }
        goal.Title = request.Title;
        goal.GoalType = request.GoalType;
        goal.Status = request.Status;
        goal.Summary = request.Summary;
        goal.UpdatedUtc = DateTimeOffset.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new GoalResult(goal.Id, goal.Title, goal.GoalType, goal.Status, goal.Summary);
    }
}

public sealed record DeleteGoalCommand(Guid GoalId, string AthleteId) : IRequest;

public sealed class DeleteGoalCommandHandler(
    IAthleteGoalRepository athleteGoalRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteGoalCommand>
{
    public async Task Handle(DeleteGoalCommand request, CancellationToken cancellationToken)
    {
        var goal = await athleteGoalRepository.GetByIdAsync(request.GoalId, cancellationToken)
            ?? throw new InvalidOperationException($"Goal {request.GoalId} was not found.");
        if (goal.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Goal {request.GoalId} was not found.");
        }
        athleteGoalRepository.Remove(goal);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateEventCommand(string AthleteId, string Title, string EventType, string EventDate, string Priority, string Location) : IRequest<EventResult>;

public sealed class CreateEventCommandHandler(
    IAthleteEventRepository athleteEventRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateEventCommand, EventResult>
{
    public async Task<EventResult> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        var athleteEvent = new AthleteEvent
        {
            AthleteId = request.AthleteId,
            Title = request.Title,
            EventType = request.EventType,
            EventDate = DateOnly.Parse(request.EventDate),
            Priority = request.Priority,
            Location = request.Location
        };
        await athleteEventRepository.AddAsync(athleteEvent, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new EventResult(athleteEvent.Id, athleteEvent.Title, athleteEvent.EventType, athleteEvent.EventDate.ToString("yyyy-MM-dd"), athleteEvent.Priority, athleteEvent.Location, athleteEvent.Location);
    }
}

public sealed record UpdateEventCommand(Guid EventId, string AthleteId, string Title, string EventType, string EventDate, string Priority, string Location) : IRequest<EventResult>;

public sealed class UpdateEventCommandHandler(
    IAthleteEventRepository athleteEventRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateEventCommand, EventResult>
{
    public async Task<EventResult> Handle(UpdateEventCommand request, CancellationToken cancellationToken)
    {
        var athleteEvent = await athleteEventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new InvalidOperationException($"Event {request.EventId} was not found.");
        if (athleteEvent.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Event {request.EventId} was not found.");
        }
        athleteEvent.Title = request.Title;
        athleteEvent.EventType = request.EventType;
        athleteEvent.EventDate = DateOnly.Parse(request.EventDate);
        athleteEvent.Priority = request.Priority;
        athleteEvent.Location = request.Location;
        athleteEvent.UpdatedUtc = DateTimeOffset.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new EventResult(athleteEvent.Id, athleteEvent.Title, athleteEvent.EventType, athleteEvent.EventDate.ToString("yyyy-MM-dd"), athleteEvent.Priority, athleteEvent.Location, athleteEvent.Location);
    }
}

public sealed record DeleteEventCommand(Guid EventId, string AthleteId) : IRequest;

public sealed class DeleteEventCommandHandler(
    IAthleteEventRepository athleteEventRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<DeleteEventCommand>
{
    public async Task Handle(DeleteEventCommand request, CancellationToken cancellationToken)
    {
        var athleteEvent = await athleteEventRepository.GetByIdAsync(request.EventId, cancellationToken)
            ?? throw new InvalidOperationException($"Event {request.EventId} was not found.");
        if (athleteEvent.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Event {request.EventId} was not found.");
        }
        athleteEventRepository.Remove(athleteEvent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

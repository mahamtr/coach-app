using CoachApp.Modules.Planning.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Availability;

public sealed record GetAvailabilityQuery(string AthleteId) : IRequest<AvailabilityResult>;

public sealed record AvailabilityResult(
    IReadOnlyList<AvailabilityBlockResult> Availability,
    IReadOnlyList<ConstraintNoteResult> Constraints);

public sealed record AvailabilityBlockResult(Guid Id, string DayOfWeek, string WindowLabel, int AvailableMinutes);

public sealed record ConstraintNoteResult(Guid Id, string Category, string Content, string Severity);

public sealed class GetAvailabilityQueryHandler(
    IAvailabilityBlockRepository availabilityBlockRepository,
    IConstraintNoteRepository constraintNoteRepository) : IRequestHandler<GetAvailabilityQuery, AvailabilityResult>
{
    public async Task<AvailabilityResult> Handle(GetAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var availability = await availabilityBlockRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);
        var constraints = await constraintNoteRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);

        return new AvailabilityResult(
            availability.Select(x => new AvailabilityBlockResult(x.Id, x.DayOfWeek, x.WindowLabel, x.AvailableMinutes)).ToList(),
            constraints.Select(x => new ConstraintNoteResult(x.Id, x.Category, x.Content, x.Severity)).ToList());
    }
}

public sealed record UpdateAvailabilityCommand(Guid BlockId, string AthleteId, int AvailableMinutes, string WindowLabel) : IRequest<AvailabilityBlockResult>;

public sealed class UpdateAvailabilityCommandHandler(
    IAvailabilityBlockRepository availabilityBlockRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateAvailabilityCommand, AvailabilityBlockResult>
{
    public async Task<AvailabilityBlockResult> Handle(UpdateAvailabilityCommand request, CancellationToken cancellationToken)
    {
        var block = await availabilityBlockRepository.GetByIdAsync(request.BlockId, cancellationToken)
            ?? throw new InvalidOperationException($"Availability block {request.BlockId} was not found.");
        if (block.AthleteId != request.AthleteId)
        {
            throw new InvalidOperationException($"Availability block {request.BlockId} was not found.");
        }
        block.AvailableMinutes = request.AvailableMinutes;
        block.WindowLabel = request.WindowLabel;
        block.UpdatedUtc = DateTimeOffset.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AvailabilityBlockResult(block.Id, block.DayOfWeek, block.WindowLabel, block.AvailableMinutes);
    }
}

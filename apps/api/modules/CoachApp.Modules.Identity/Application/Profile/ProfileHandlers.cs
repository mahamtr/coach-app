using CoachApp.Modules.Identity.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Identity.Application.Profile;

public sealed record GetProfileQuery(string AthleteId) : IRequest<ProfileResult>;

public sealed record ProfileResult(
    Guid Id,
    string DisplayName,
    string PrimarySport,
    string Goal,
    string Location,
    string Bio,
    string Units,
    string TimeZone,
    bool GarminConnected);

public sealed class GetProfileQueryHandler(
    IAthleteProfileRepository athleteProfileRepository) : IRequestHandler<GetProfileQuery, ProfileResult>
{
    public async Task<ProfileResult> Handle(GetProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await athleteProfileRepository.GetByAthleteIdAsync(request.AthleteId, cancellationToken);
        return new ProfileResult(
            profile.Id,
            profile.DisplayName,
            profile.PrimarySport,
            profile.Goal,
            profile.Location,
            profile.Bio,
            profile.Units,
            profile.TimeZone,
            profile.GarminConnected);
    }
}

public sealed record UpdateProfileCommand(string AthleteId, string DisplayName, string Goal, string Bio, string Units) : IRequest<UpdateProfileResult>;

public sealed record UpdateProfileResult(Guid Id, string DisplayName, string Goal, string Bio, string Units);

public sealed class UpdateProfileCommandHandler(
    IAthleteProfileRepository athleteProfileRepository,
    IUnitOfWork unitOfWork) : IRequestHandler<UpdateProfileCommand, UpdateProfileResult>
{
    public async Task<UpdateProfileResult> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await athleteProfileRepository.GetByAthleteIdAsync(request.AthleteId, cancellationToken);
        profile.DisplayName = request.DisplayName;
        profile.Goal = request.Goal;
        profile.Bio = request.Bio;
        profile.Units = request.Units;
        profile.UpdatedUtc = DateTimeOffset.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new UpdateProfileResult(profile.Id, profile.DisplayName, profile.Goal, profile.Bio, profile.Units);
    }
}

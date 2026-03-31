using CoachApp.Modules.Identity.Application.Repositories;
using CoachApp.SharedKernel.Persistence;
using MediatR;

namespace CoachApp.Modules.Identity.Application.Auth;

public sealed record SignUpCommand(string Email, string Password) : IRequest<AuthSessionResult>;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthSessionResult>;

public sealed record GetCurrentUserQuery(Guid UserId) : IRequest<CurrentUserResult>;

public sealed record AuthSessionResult(
    Guid UserId,
    string Email,
    string AuthProvider,
    string AccessToken,
    bool HasAthleteProfile,
    string AthleteId);

public sealed record CurrentUserResult(
    Guid UserId,
    string Email,
    string AuthProvider,
    bool HasAthleteProfile,
    string AthleteId);

public interface IPasswordHasher
{
    (string Hash, string Salt) Hash(string password);

    bool Verify(string password, string hash, string salt);
}

public interface ISessionTokenService
{
    string GenerateToken();

    string HashToken(string token);
}

public sealed class SignUpCommandHandler(
    IAppUserRepository appUserRepository,
    IAppUserSessionRepository appUserSessionRepository,
    IPasswordHasher passwordHasher,
    ISessionTokenService sessionTokenService,
    IUnitOfWork unitOfWork) : IRequestHandler<SignUpCommand, AuthSessionResult>
{
    public async Task<AuthSessionResult> Handle(SignUpCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await appUserRepository.GetByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        var (hash, salt) = passwordHasher.Hash(request.Password);
        var user = new AppUser
        {
            Email = normalizedEmail,
            PasswordHash = hash,
            PasswordSalt = salt
        };
        await appUserRepository.AddAsync(user, cancellationToken);

        var accessToken = sessionTokenService.GenerateToken();
        await appUserSessionRepository.AddAsync(new AppUserSession
        {
            UserId = user.UserId,
            TokenHash = sessionTokenService.HashToken(accessToken),
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30),
            LastUsedUtc = DateTimeOffset.UtcNow
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AuthSessionResult(user.UserId, user.Email, user.AuthProvider, accessToken, false, string.Empty);
    }
}

public sealed class LoginCommandHandler(
    IAppUserRepository appUserRepository,
    IAppUserSessionRepository appUserSessionRepository,
    IPasswordHasher passwordHasher,
    ISessionTokenService sessionTokenService,
    IUnitOfWork unitOfWork) : IRequestHandler<LoginCommand, AuthSessionResult>
{
    public async Task<AuthSessionResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await appUserRepository.GetByEmailAsync(normalizedEmail, cancellationToken)
            ?? throw new InvalidOperationException("Invalid email or password.");

        if (!user.IsActive || !passwordHasher.Verify(request.Password, user.PasswordHash, user.PasswordSalt))
        {
            throw new InvalidOperationException("Invalid email or password.");
        }

        var accessToken = sessionTokenService.GenerateToken();
        await appUserSessionRepository.AddAsync(new AppUserSession
        {
            UserId = user.UserId,
            TokenHash = sessionTokenService.HashToken(accessToken),
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30),
            LastUsedUtc = DateTimeOffset.UtcNow
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new AuthSessionResult(user.UserId, user.Email, user.AuthProvider, accessToken, !string.IsNullOrWhiteSpace(user.AthleteId), user.AthleteId);
    }
}

public sealed class GetCurrentUserQueryHandler(
    IAppUserRepository appUserRepository) : IRequestHandler<GetCurrentUserQuery, CurrentUserResult>
{
    public async Task<CurrentUserResult> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        var user = await appUserRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException($"User {request.UserId} was not found.");

        return new CurrentUserResult(
            user.UserId,
            user.Email,
            user.AuthProvider,
            !string.IsNullOrWhiteSpace(user.AthleteId),
            user.AthleteId);
    }
}

using System.Security.Cryptography;
using System.Text;
using CoachApp.Modules.Identity.Application.Auth;
using CoachApp.Modules.Identity.Application.Repositories;
using CoachApp.Modules.Identity.Application.Services;
using Microsoft.AspNetCore.Http;

namespace CoachApp.Infrastructure.Auth;

public sealed class CurrentUserContext(
    IHttpContextAccessor httpContextAccessor,
    IAppUserRepository appUserRepository,
    IAppUserSessionRepository appUserSessionRepository,
    ISessionTokenService sessionTokenService) : ICurrentUserContext
{
    private const string CacheKey = "__coachapp_current_user";

    public async Task<CurrentUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return null;
        }

        if (httpContext.Items.TryGetValue(CacheKey, out var cached))
        {
            return cached as CurrentUser;
        }

        var authorization = httpContext.Request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var session = await appUserSessionRepository.GetActiveByTokenHashAsync(sessionTokenService.HashToken(token), cancellationToken);
        if (session is null)
        {
            return null;
        }

        var user = await appUserRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        session.LastUsedUtc = DateTimeOffset.UtcNow;
        var currentUser = new CurrentUser(user.UserId, user.Email, user.AuthProvider, user.AthleteId, user.IsActive);
        httpContext.Items[CacheKey] = currentUser;
        return currentUser;
    }
}

public sealed class UserAthleteResolver(IAppUserRepository appUserRepository) : IUserAthleteResolver
{
    public async Task<string?> GetAthleteIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await appUserRepository.GetByIdAsync(userId, cancellationToken);
        return string.IsNullOrWhiteSpace(user?.AthleteId) ? null : user!.AthleteId;
    }
}

public sealed class PasswordHasher : IPasswordHasher
{
    public (string Hash, string Salt) Hash(string password)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, 100_000, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    public bool Verify(string password, string hash, string salt)
    {
        var expected = Convert.FromBase64String(hash);
        var saltBytes = Convert.FromBase64String(salt);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

public sealed class SessionTokenService : ISessionTokenService
{
    public string GenerateToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    }

    public string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}

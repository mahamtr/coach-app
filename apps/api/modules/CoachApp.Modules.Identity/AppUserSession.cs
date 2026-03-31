using CoachApp.SharedKernel;

namespace CoachApp.Modules.Identity;

public sealed class AppUserSession : Entity
{
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }
    public DateTimeOffset? LastUsedUtc { get; set; }
    public bool IsRevoked { get; set; }
}

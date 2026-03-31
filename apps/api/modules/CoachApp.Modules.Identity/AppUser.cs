using CoachApp.SharedKernel;

namespace CoachApp.Modules.Identity;

public sealed class AppUser : Entity
{
    public Guid UserId { get; set; } = Guid.NewGuid();
    public string SupabaseUserId { get; set; } = string.Empty;
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string PasswordSalt { get; set; }
    public string AuthProvider { get; set; } = "LocalPlaceholder";
    public bool IsActive { get; set; } = true;
    public string AthleteId { get; set; } = string.Empty;
}

using CoachApp.SharedKernel;

namespace CoachApp.Modules.AI;

public sealed class ChatMessage : Entity
{
    public required string ChatThreadId { get; set; }
    public required string Role { get; set; }
    public required string Content { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
}

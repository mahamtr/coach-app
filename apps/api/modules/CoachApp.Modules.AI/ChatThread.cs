using CoachApp.SharedKernel;

namespace CoachApp.Modules.AI;

public sealed class ChatThread : Entity
{
    public required string AthleteId { get; set; }
    public required string Title { get; set; }
}

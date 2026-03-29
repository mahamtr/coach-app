using CoachApp.SharedKernel;

namespace CoachApp.Modules.Activities;

public sealed class AthleteNote : Entity
{
    public required string AthleteId { get; set; }
    public required string ParentType { get; set; }
    public required string ParentId { get; set; }
    public required string Content { get; set; }
    public DataProvenanceKind Provenance { get; set; } = DataProvenanceKind.Imported;
}

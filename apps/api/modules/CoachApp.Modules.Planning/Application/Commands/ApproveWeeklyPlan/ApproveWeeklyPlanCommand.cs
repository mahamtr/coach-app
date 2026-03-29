using MediatR;

namespace CoachApp.Modules.Planning.Application.Commands.ApproveWeeklyPlan;

public sealed record ApproveWeeklyPlanCommand(string AthleteId) : IRequest<ApproveWeeklyPlanResult>;

public sealed record ApproveWeeklyPlanResult(Guid Id, string Status, bool IsApproved);

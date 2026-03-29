using MediatR;

namespace CoachApp.Modules.Planning.Application.Queries.GetPlanningWeek;

public sealed record GetPlanningWeekQuery(string AthleteId) : IRequest<PlanningWeekResult>;

using MediatR;

namespace CoachApp.Modules.Analytics.Application.Queries.GetDashboard;

public sealed record GetDashboardQuery(string AthleteId) : IRequest<DashboardResult>;

using CoachApp.Api.Features;
using CoachApp.Modules.Planning.Application.Calendar;
using MediatR;

namespace CoachApp.Api.Features.Calendar;

public static class CalendarEndpoints
{
    public static IEndpointRouteBuilder MapCalendarEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/calendar", async (ISender sender, string? weekStart, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetCalendarWeekQuery(DemoAthlete.Id, weekStart), cancellationToken)));

        app.MapGet("/api/calendar/month", async (ISender sender, string? monthStart, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetCalendarMonthQuery(DemoAthlete.Id, monthStart), cancellationToken)));

        return app;
    }
}

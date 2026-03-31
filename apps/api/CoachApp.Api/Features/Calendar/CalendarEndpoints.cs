using CoachApp.Api.Features;
using CoachApp.Modules.Identity.Application.Services;
using CoachApp.Modules.Planning.Application.Calendar;
using MediatR;

namespace CoachApp.Api.Features.Calendar;

public static class CalendarEndpoints
{
    public static IEndpointRouteBuilder MapCalendarEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/calendar", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, string? weekStart, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(await sender.Send(new GetCalendarWeekQuery(string.Empty, weekStart), cancellationToken));
            }

            return Results.Ok(await sender.Send(new GetCalendarWeekQuery(currentUser.AthleteId, weekStart), cancellationToken));
        });

        app.MapGet("/api/calendar/month", async (HttpContext httpContext, ICurrentUserContext currentUserContext, ISender sender, string? monthStart, CancellationToken cancellationToken) =>
        {
            var currentUser = await currentUserContext.GetCurrentUserOrWriteUnauthorizedAsync(httpContext, cancellationToken);
            if (currentUser is null)
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(currentUser.AthleteId))
            {
                return Results.Ok(await sender.Send(new GetCalendarMonthQuery(string.Empty, monthStart), cancellationToken));
            }

            return Results.Ok(await sender.Send(new GetCalendarMonthQuery(currentUser.AthleteId, monthStart), cancellationToken));
        });

        return app;
    }
}

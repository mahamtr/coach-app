using CoachApp.Modules.Activities.Application.Repositories;
using CoachApp.Modules.Planning.Application.Repositories;
using MediatR;

namespace CoachApp.Modules.Planning.Application.Calendar;

public sealed record GetCalendarWeekQuery(string AthleteId, string? WeekStart) : IRequest<CalendarWeekResult>;

public sealed record CalendarWeekResult(
    string WeekStart,
    string WeekLabel,
    int TotalPlannedLoad,
    int TotalCompletedSessions,
    IReadOnlyList<CalendarWeekDayResult> Days);

public sealed record CalendarWeekDayResult(
    string Date,
    string Weekday,
    int TotalPlannedLoad,
    int AvailableMinutes,
    string AvailabilityWindow,
    IReadOnlyList<CalendarDayEventResult> Events,
    IReadOnlyList<CalendarDayWorkoutResult> Workouts);

public sealed record CalendarDayWorkoutResult(
    Guid Id,
    string Title,
    string Sport,
    string Status,
    DateTimeOffset ScheduledUtc,
    int PlannedLoad,
    string ZoneFocus,
    string PublishingState,
    Guid? CompletedActivityId);

public sealed record CalendarDayEventResult(Guid Id, string Title, string Priority);

public sealed class GetCalendarWeekQueryHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IImportedActivityRepository importedActivityRepository,
    IAthleteEventRepository athleteEventRepository,
    IAvailabilityBlockRepository availabilityBlockRepository) : IRequestHandler<GetCalendarWeekQuery, CalendarWeekResult>
{
    public async Task<CalendarWeekResult> Handle(GetCalendarWeekQuery request, CancellationToken cancellationToken)
    {
        var requestedWeek = string.IsNullOrWhiteSpace(request.WeekStart)
            ? StartOfWeek(DateOnly.FromDateTime(DateTime.UtcNow))
            : DateOnly.Parse(request.WeekStart);

        var currentPlan = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        var workouts = await plannedWorkoutRepository.ListForAthleteInDateRangeAsync(
            request.AthleteId,
            currentPlan.Id.ToString(),
            requestedWeek,
            requestedWeek.AddDays(6),
            cancellationToken);
        var workoutIds = workouts.Select(x => x.Id.ToString()).ToArray();
        var activities = await importedActivityRepository.ListForAthleteAndPlannedWorkoutIdsAsync(
            request.AthleteId,
            workoutIds,
            cancellationToken);
        var events = await athleteEventRepository.ListForAthleteInDateRangeAsync(
            request.AthleteId,
            requestedWeek,
            requestedWeek.AddDays(6),
            cancellationToken);
        var availability = await availabilityBlockRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);

        var days = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var day = requestedWeek.AddDays(offset);
                var dayName = day.DayOfWeek.ToString();
                var dayWorkouts = workouts
                    .Where(x => DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) == day)
                    .Select(x => new CalendarDayWorkoutResult(
                        x.Id,
                        x.Title,
                        x.Sport,
                        x.Status,
                        x.ScheduledUtc,
                        x.PlannedLoad,
                        x.ZoneFocus,
                        x.PublishingState,
                        activities.FirstOrDefault(a => a.PlannedWorkoutId == x.Id.ToString())?.Id))
                    .ToList();
                var dayEvents = events
                    .Where(x => x.EventDate == day)
                    .Select(x => new CalendarDayEventResult(x.Id, x.Title, x.Priority))
                    .ToList();
                var dayAvailability = availability.FirstOrDefault(x => x.DayOfWeek == dayName);

                return new CalendarWeekDayResult(
                    day.ToString("yyyy-MM-dd"),
                    dayName[..3].ToUpperInvariant(),
                    dayWorkouts.Sum(x => x.PlannedLoad),
                    dayAvailability?.AvailableMinutes ?? 0,
                    dayAvailability?.WindowLabel ?? "Unavailable",
                    dayEvents,
                    dayWorkouts);
            })
            .ToList();

        return new CalendarWeekResult(
            requestedWeek.ToString("yyyy-MM-dd"),
            $"Build Week · {requestedWeek:MMM d} to {requestedWeek.AddDays(6):MMM d}",
            workouts.Sum(x => x.PlannedLoad),
            activities.Count,
            days);
    }

    private static DateOnly StartOfWeek(DateOnly today)
    {
        var diff = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-diff);
    }
}

public sealed record GetCalendarMonthQuery(string AthleteId, string? MonthStart) : IRequest<CalendarMonthResult>;

public sealed record CalendarMonthResult(
    string MonthStart,
    string MonthLabel,
    string GridStart,
    IReadOnlyList<CalendarMonthWeeklySummaryResult> WeeklySummaries,
    IReadOnlyList<CalendarMonthCellResult> Cells);

public sealed record CalendarMonthWeeklySummaryResult(string WeekStart, string Label, int PlannedLoad, int WorkoutCount);

public sealed record CalendarMonthCellResult(
    string Date,
    int DayNumber,
    bool InMonth,
    int AvailableMinutes,
    int TotalPlannedLoad,
    int EventCount,
    IReadOnlyList<CalendarMonthWorkoutResult> Workouts,
    IReadOnlyList<CalendarDayEventResult> Events);

public sealed record CalendarMonthWorkoutResult(
    Guid Id,
    string Title,
    string Sport,
    string Status,
    int PlannedLoad,
    Guid? CompletedActivityId);

public sealed class GetCalendarMonthQueryHandler(
    IWeeklyPlanRepository weeklyPlanRepository,
    IPlannedWorkoutRepository plannedWorkoutRepository,
    IImportedActivityRepository importedActivityRepository,
    IAthleteEventRepository athleteEventRepository,
    IAvailabilityBlockRepository availabilityBlockRepository) : IRequestHandler<GetCalendarMonthQuery, CalendarMonthResult>
{
    public async Task<CalendarMonthResult> Handle(GetCalendarMonthQuery request, CancellationToken cancellationToken)
    {
        var requestedMonth = string.IsNullOrWhiteSpace(request.MonthStart)
            ? new DateOnly(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)
            : DateOnly.Parse(request.MonthStart);
        requestedMonth = new DateOnly(requestedMonth.Year, requestedMonth.Month, 1);

        var currentPlan = await weeklyPlanRepository.GetCurrentForAthleteAsync(request.AthleteId, cancellationToken);
        var gridStart = StartOfWeek(requestedMonth);
        var gridEnd = gridStart.AddDays(41);
        var workouts = await plannedWorkoutRepository.ListForAthleteInDateRangeAsync(
            request.AthleteId,
            currentPlan.Id.ToString(),
            gridStart,
            gridEnd,
            cancellationToken);
        var workoutIds = workouts.Select(x => x.Id.ToString()).ToArray();
        var activities = await importedActivityRepository.ListForAthleteAndPlannedWorkoutIdsAsync(
            request.AthleteId,
            workoutIds,
            cancellationToken);
        var events = await athleteEventRepository.ListForAthleteInDateRangeAsync(
            request.AthleteId,
            gridStart,
            gridEnd,
            cancellationToken);
        var availability = await availabilityBlockRepository.ListForAthleteAsync(request.AthleteId, cancellationToken);

        var cells = Enumerable.Range(0, 42)
            .Select(offset =>
            {
                var day = gridStart.AddDays(offset);
                var dayName = day.DayOfWeek.ToString();
                var dayWorkouts = workouts.Where(x => DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime) == day).ToList();
                var dayEvents = events.Where(x => x.EventDate == day).ToList();
                var available = availability.FirstOrDefault(x => x.DayOfWeek == dayName);

                return new CalendarMonthCellResult(
                    day.ToString("yyyy-MM-dd"),
                    day.Day,
                    day.Month == requestedMonth.Month,
                    available?.AvailableMinutes ?? 0,
                    dayWorkouts.Sum(x => x.PlannedLoad),
                    dayEvents.Count,
                    dayWorkouts.Select(x => new CalendarMonthWorkoutResult(
                        x.Id,
                        x.Title,
                        x.Sport,
                        x.Status,
                        x.PlannedLoad,
                        activities.FirstOrDefault(a => a.PlannedWorkoutId == x.Id.ToString())?.Id))
                    .ToList(),
                    dayEvents.Select(x => new CalendarDayEventResult(x.Id, x.Title, x.Priority)).ToList());
            })
            .ToList();

        var weeklySummaries = Enumerable.Range(0, 6)
            .Select(index =>
            {
                var start = gridStart.AddDays(index * 7);
                var end = start.AddDays(6);
                var weekWorkouts = workouts
                    .Where(x =>
                    {
                        var day = DateOnly.FromDateTime(x.ScheduledUtc.UtcDateTime);
                        return day >= start && day <= end;
                    })
                    .ToList();

                return new CalendarMonthWeeklySummaryResult(
                    start.ToString("yyyy-MM-dd"),
                    $"{start:MMM d} - {end:MMM d}",
                    weekWorkouts.Sum(x => x.PlannedLoad),
                    weekWorkouts.Count);
            })
            .ToList();

        return new CalendarMonthResult(
            requestedMonth.ToString("yyyy-MM-dd"),
            $"{requestedMonth:MMMM yyyy}",
            gridStart.ToString("yyyy-MM-dd"),
            weeklySummaries,
            cells);
    }

    private static DateOnly StartOfWeek(DateOnly today)
    {
        var diff = ((int)today.DayOfWeek + 6) % 7;
        return today.AddDays(-diff);
    }
}

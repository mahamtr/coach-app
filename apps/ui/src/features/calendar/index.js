import React, { useEffect, useMemo, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { calendarApi } from '../../lib/api/calendarApi';
import { workoutsApi } from '../../lib/api/workoutsApi';
import { ErrorState, LoadingState, PrimaryButton, Screen, SectionCard } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';

const sportFilters = ['All', 'Bike', 'Run', 'Swim'];
const statusFilters = ['All', 'Planned', 'Completed', 'Approved'];
const densityModes = ['Compact', 'Comfortable'];

function currentWeekStart() {
  const now = new Date();
  const day = (now.getUTCDay() + 6) % 7;
  now.setUTCDate(now.getUTCDate() - day);
  return now.toISOString().slice(0, 10);
}

function currentMonthStart() {
  const now = new Date();
  return new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1)).toISOString().slice(0, 10);
}

function currentDateIso() {
  return new Date().toISOString().slice(0, 10);
}

export function CalendarScreen({ onOpenWorkout, onOpenActivity }) {
  const { width } = useWindowDimensions();
  const [weekStart, setWeekStart] = useState(currentWeekStart());
  const [monthStart, setMonthStart] = useState(currentMonthStart());
  const [viewMode, setViewMode] = useState('week');
  const [sportFilter, setSportFilter] = useState('All');
  const [statusFilter, setStatusFilter] = useState('All');
  const [density, setDensity] = useState('Comfortable');
  const [moveSelection, setMoveSelection] = useState(null);
  const [mobileFiltersOpen, setMobileFiltersOpen] = useState(false);
  const [selectedMonthDate, setSelectedMonthDate] = useState(null);

  const weekState = useAsyncData(() => calendarApi.getWeek(weekStart), [weekStart]);
  const monthState = useAsyncData(() => calendarApi.getMonth(monthStart), [monthStart]);
  const activeState = viewMode === 'week' ? weekState : monthState;
  const isPhone = width < 640;
  const isNarrow = width < 980;
  const summaryStrip = buildSummaryStrip(weekState.data, monthState.data, viewMode);
  const filteredWeekDays = useMemo(
    () => (weekState.data?.days ?? []).map((day) => filterDay(day, { sportFilter, statusFilter })),
    [weekState.data, sportFilter, statusFilter],
  );
  const filteredMonthCells = useMemo(
    () => (monthState.data?.cells ?? []).map((cell) => filterDay(cell, { sportFilter, statusFilter })),
    [monthState.data, sportFilter, statusFilter],
  );
  const selectedMonthCell = filteredMonthCells.find((cell) => cell.date === selectedMonthDate)
    ?? filteredMonthCells.find((cell) => cell.inMonth)
    ?? filteredMonthCells[0];

  useEffect(() => {
    if (!monthState.data?.cells?.length) {
      return;
    }

    const visibleDates = new Set(monthState.data.cells.map((cell) => cell.date));
    const inMonthCells = monthState.data.cells.filter((cell) => cell.inMonth);
    const today = currentDateIso();
    const nextSelectedDate = visibleDates.has(today)
      ? today
      : (inMonthCells[0]?.date ?? monthState.data.cells[0]?.date ?? null);

    setSelectedMonthDate(nextSelectedDate);
  }, [monthState.data?.monthStart]);

  if (activeState.loading) return <Screen><LoadingState label="Loading calendar" /></Screen>;
  if (activeState.error) return <Screen><ErrorState title="Calendar failed to load" error={activeState.error} onRetry={activeState.reload} /></Screen>;

  const moveRange = (delta) => {
    if (viewMode === 'week') {
      const date = new Date(`${weekStart}T00:00:00Z`);
      date.setUTCDate(date.getUTCDate() + delta * 7);
      setWeekStart(date.toISOString().slice(0, 10));
      return;
    }

    const date = new Date(`${monthStart}T00:00:00Z`);
    date.setUTCMonth(date.getUTCMonth() + delta);
    setMonthStart(new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), 1)).toISOString().slice(0, 10));
  };

  const handleMoveToDay = async (targetDate) => {
    if (!moveSelection) {
      return;
    }

    await workoutsApi.moveWorkout(moveSelection.id, targetDate);
    setMoveSelection(null);
    weekState.reload();
    monthState.reload();
  };

  return (
    <Screen>
      <SectionCard eyebrow="TRAINING CALENDAR" title={viewMode === 'week' ? weekState.data.weekLabel : monthState.data.monthLabel}>
        <View style={styles.topStack}>
          <View style={styles.switchRow}>
            <SwitchChip label="MONTH" active={viewMode === 'month'} onPress={() => setViewMode('month')} />
            <SwitchChip label="WEEK" active={viewMode === 'week'} onPress={() => setViewMode('week')} />
          </View>

          <SectionCard title={viewMode === 'week' ? 'Planning center' : 'Month overview'}>
            <View style={styles.navigationRow}>
              <PrimaryButton label={viewMode === 'week' ? 'Previous week' : 'Previous month'} onPress={() => moveRange(-1)} tone="muted" />
              <PrimaryButton label={viewMode === 'week' ? 'Next week' : 'Next month'} onPress={() => moveRange(1)} tone="muted" />
            </View>

            {isPhone ? (
              <>
                <Pressable
                  accessibilityRole="button"
                  accessibilityLabel="Toggle filters"
                  onPress={() => setMobileFiltersOpen((open) => !open)}
                  style={({ pressed }) => [styles.mobileFiltersToggle, pressed && styles.pressed]}
                >
                  <Text style={styles.mobileFiltersLabel}>{mobileFiltersOpen ? 'Hide filters' : 'Filters'}</Text>
                  <Text style={styles.mobileFiltersMeta}>{mobileFiltersOpen ? 'Collapse controls' : 'Sport, status, density'}</Text>
                </Pressable>
                {mobileFiltersOpen ? (
                  <View style={styles.mobileFiltersPanel}>
                    <FilterRow label="Sport" options={sportFilters} value={sportFilter} onChange={setSportFilter} />
                    <FilterRow label="Status" options={statusFilters} value={statusFilter} onChange={setStatusFilter} />
                    <FilterRow label="Density" options={densityModes} value={density} onChange={setDensity} />
                  </View>
                ) : null}
              </>
            ) : (
              <>
                <FilterRow label="Sport" options={sportFilters} value={sportFilter} onChange={setSportFilter} />
                <FilterRow label="Status" options={statusFilters} value={statusFilter} onChange={setStatusFilter} />
                <FilterRow label="Density" options={densityModes} value={density} onChange={setDensity} />
              </>
            )}

            <ScrollView horizontal showsHorizontalScrollIndicator={false}>
              <View style={styles.summaryStrip}>
                {summaryStrip.map((item) => (
                  <SummaryPill key={item.label} label={item.label} value={item.value} />
                ))}
              </View>
            </ScrollView>
          </SectionCard>

          {moveSelection ? (
            <View style={styles.moveBanner}>
              <Text style={styles.moveBannerText}>
                Move mode: tap a day to place {moveSelection.title}
              </Text>
              <Pressable onPress={() => setMoveSelection(null)} style={({ pressed }) => [styles.bannerButton, pressed && styles.pressed]}>
                <Text style={styles.bannerButtonLabel}>Cancel</Text>
              </Pressable>
            </View>
          ) : null}
        </View>
      </SectionCard>

      {viewMode === 'week' ? (
        isPhone ? (
          <MobileWeekAgenda
            days={filteredWeekDays}
            density={density}
            moveSelection={moveSelection}
            onMoveSelection={setMoveSelection}
            onMoveToDay={handleMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        ) : (
          <WeekBoard
            data={weekState.data}
            isNarrow={isNarrow}
            density={density}
            filters={{ sportFilter, statusFilter }}
            moveSelection={moveSelection}
            onMoveSelection={setMoveSelection}
            onMoveToDay={handleMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        )
      ) : (
        isPhone ? (
          <MobileMonthAgenda
            data={monthState.data}
            cells={filteredMonthCells}
            selectedDate={selectedMonthDate}
            selectedCell={selectedMonthCell}
            density={density}
            moveSelection={moveSelection}
            onSelectDate={setSelectedMonthDate}
            onMoveSelection={setMoveSelection}
            onMoveToDay={handleMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        ) : (
          <MonthBoard
            data={monthState.data}
            isNarrow={isNarrow}
            density={density}
            filters={{ sportFilter, statusFilter }}
            moveSelection={moveSelection}
            onMoveSelection={setMoveSelection}
            onMoveToDay={handleMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        )
      )}
    </Screen>
  );
}

function WeekBoard({
  data,
  isNarrow,
  density,
  filters,
  moveSelection,
  onMoveSelection,
  onMoveToDay,
  onOpenWorkout,
  onOpenActivity,
}) {
  return (
    <ScrollView horizontal={isNarrow} showsHorizontalScrollIndicator={false}>
      <View style={[styles.weekBoard, isNarrow && styles.weekBoardScroll]}>
        {data.days.map((day) => (
          <DayColumn
            key={day.date}
            day={filterDay(day, filters)}
            compact={density === 'Compact'}
            moveSelection={moveSelection}
            onMoveSelection={onMoveSelection}
            onMoveToDay={onMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        ))}
      </View>
    </ScrollView>
  );
}

function MonthBoard({
  data,
  isNarrow,
  density,
  filters,
  moveSelection,
  onMoveSelection,
  onMoveToDay,
  onOpenWorkout,
  onOpenActivity,
}) {
  const cells = data.cells.map((cell) => filterDay(cell, filters));

  return (
    <View style={styles.monthShell}>
      <View style={styles.weekdayRow}>
        {['SUN', 'MON', 'TUE', 'WED', 'THU', 'FRI', 'SAT'].map((label) => (
          <Text key={label} style={styles.weekdayLabel}>{label}</Text>
        ))}
      </View>
      <View style={styles.monthGrid}>
        {cells.map((cell) => (
          <MonthCell
            key={cell.date}
            cell={cell}
            compact={density === 'Compact'}
            moveSelection={moveSelection}
            onMoveSelection={onMoveSelection}
            onMoveToDay={onMoveToDay}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        ))}
      </View>
      <ScrollView horizontal showsHorizontalScrollIndicator={false}>
        <View style={styles.summaryStrip}>
          {data.weeklySummaries.map((item) => (
            <SummaryPill key={item.label} label={item.label} value={`${item.plannedLoad} load · ${item.workoutCount} workouts`} />
          ))}
        </View>
      </ScrollView>
    </View>
  );
}

function MobileWeekAgenda({
  days,
  density,
  moveSelection,
  onMoveSelection,
  onMoveToDay,
  onOpenWorkout,
  onOpenActivity,
}) {
  return (
    <View style={styles.mobileAgendaStack}>
      <SectionCard title="Week agenda">
        <Text style={styles.mobileSectionBody}>
          Read the week vertically and tap a day card when moving a workout.
        </Text>
      </SectionCard>

      {days.map((day) => (
        <AgendaDayCard
          key={day.date}
          day={day}
          compact={density === 'Compact'}
          limit={2}
          moveSelection={moveSelection}
          onMoveSelection={onMoveSelection}
          onMoveToDay={onMoveToDay}
          onOpenWorkout={onOpenWorkout}
          onOpenActivity={onOpenActivity}
        />
      ))}
    </View>
  );
}

function MobileMonthAgenda({
  data,
  cells,
  selectedDate,
  selectedCell,
  density,
  moveSelection,
  onSelectDate,
  onMoveSelection,
  onMoveToDay,
  onOpenWorkout,
  onOpenActivity,
}) {
  return (
    <View style={styles.mobileAgendaStack}>
      <SectionCard title="Month picker">
        <Text style={styles.mobileSectionBody}>
          Pick a date, then review the selected day below.
        </Text>
        <View style={styles.mobileWeekdayRow}>
          {['SUN', 'MON', 'TUE', 'WED', 'THU', 'FRI', 'SAT'].map((label) => (
            <Text key={label} style={styles.mobileWeekdayLabel}>{label}</Text>
          ))}
        </View>
        <View style={styles.mobileMonthGrid}>
          {cells.map((cell) => (
            <Pressable
              key={cell.date}
              accessibilityRole="button"
              accessibilityLabel={`Select ${cell.date}`}
              onPress={() => onSelectDate(cell.date)}
              style={({ pressed }) => [
                styles.mobileMonthCell,
                !cell.inMonth && styles.mobileMonthCellMuted,
                selectedDate === cell.date && styles.mobileMonthCellSelected,
                pressed && styles.pressed,
              ]}
            >
              <Text style={[styles.mobileMonthCellDay, !cell.inMonth && styles.monthDayMuted, selectedDate === cell.date && styles.mobileMonthCellDaySelected]}>
                {cell.dayNumber}
              </Text>
              <Text style={[styles.mobileMonthCellLoad, selectedDate === cell.date && styles.mobileMonthCellLoadSelected]}>
                {cell.totalPlannedLoad}
              </Text>
            </Pressable>
          ))}
        </View>
      </SectionCard>

      <SectionCard title="Selected day">
        <Text style={styles.mobileSectionBody}>
          {selectedCell ? formatSelectedDayLabel(selectedCell.date) : data.monthLabel}
        </Text>
      </SectionCard>

      {selectedCell ? (
        <AgendaDayCard
          day={selectedCell}
          compact={density === 'Compact'}
          limit={3}
          moveSelection={moveSelection}
          onMoveSelection={onMoveSelection}
          onMoveToDay={onMoveToDay}
          onOpenWorkout={onOpenWorkout}
          onOpenActivity={onOpenActivity}
        />
      ) : null}
    </View>
  );
}

function AgendaDayCard({
  day,
  compact,
  limit,
  moveSelection,
  onMoveSelection,
  onMoveToDay,
  onOpenWorkout,
  onOpenActivity,
}) {
  const visibleWorkouts = day.workouts.slice(0, limit);
  const remainingWorkouts = Math.max(day.workouts.length - visibleWorkouts.length, 0);
  const visibleActivities = day.activities.slice(0, limit);
  const remainingActivities = Math.max(day.activities.length - visibleActivities.length, 0);

  return (
    <Pressable
      accessibilityLabel={`Day ${day.date}`}
      onPress={() => (moveSelection ? onMoveToDay(day.date) : undefined)}
      style={({ pressed }) => [
        styles.agendaDayCard,
        moveSelection && styles.dayColumnDropTarget,
        pressed && styles.pressed,
      ]}
    >
      <View style={styles.agendaDayHeader}>
        <View style={styles.agendaDayTitleBlock}>
          <Text style={styles.dayWeekday}>{day.weekday}</Text>
          <Text style={styles.agendaDayDate}>{formatSelectedDayLabel(day.date)}</Text>
        </View>
        <Text style={styles.agendaDayLoad}>{day.totalPlannedLoad} load</Text>
      </View>

      <View style={styles.agendaMetaRow}>
        <Text style={styles.dayMetaText}>{day.availableMinutes} min</Text>
        <Text style={styles.dayWindow}>{day.availabilityWindow}</Text>
      </View>

      {day.events?.length ? (
        <View style={styles.eventStack}>
          {day.events.map((event) => (
            <View key={String(event.id)} style={styles.eventBadge}>
              <Text style={styles.eventText}>{event.priority} · {event.title}</Text>
            </View>
          ))}
        </View>
      ) : null}

      <View style={styles.workoutStack}>
        {visibleWorkouts.length === 0 && visibleActivities.length === 0 ? (
          <View style={styles.restCard}>
            <Text style={styles.restLabel}>Rest / open day</Text>
          </View>
        ) : (
          visibleWorkouts.map((workout) => (
            <WorkoutChip
              key={String(workout.id)}
              workout={workout}
              compact={compact}
              onMoveSelection={onMoveSelection}
              onOpenWorkout={onOpenWorkout}
              onOpenActivity={onOpenActivity}
            />
          ))
        )}
        {remainingWorkouts > 0 ? <Text style={styles.moreText}>+{remainingWorkouts} more</Text> : null}
      </View>

      {visibleActivities.length ? (
        <View style={styles.activityStack}>
          {visibleActivities.map((activity) => (
            <ActivityChip
              key={String(activity.id)}
              activity={activity}
              compact={compact}
              onOpenActivity={onOpenActivity}
            />
          ))}
          {remainingActivities > 0 ? <Text style={styles.moreText}>+{remainingActivities} more activities</Text> : null}
        </View>
      ) : null}
    </Pressable>
  );
}

function DayColumn({ day, compact, moveSelection, onMoveSelection, onMoveToDay, onOpenWorkout, onOpenActivity }) {
  return (
    <Pressable onPress={() => (moveSelection ? onMoveToDay(day.date) : undefined)} style={({ pressed }) => [styles.dayColumn, compact && styles.dayColumnCompact, moveSelection && styles.dayColumnDropTarget, pressed && styles.pressed]}>
      <View style={styles.dayHeader}>
        <Text style={styles.dayWeekday}>{day.weekday}</Text>
        <Text style={styles.dayDate}>{day.date.slice(8)}</Text>
      </View>

      <View style={styles.dayMeta}>
        <Text style={styles.dayMetaText}>{day.totalPlannedLoad} load</Text>
        <Text style={styles.dayMetaText}>{day.availableMinutes} min</Text>
      </View>
      <Text style={styles.dayWindow}>{day.availabilityWindow}</Text>

      {day.events?.length ? (
        <View style={styles.eventStack}>
          {day.events.map((event) => (
            <View key={String(event.id)} style={styles.eventBadge}>
              <Text style={styles.eventText}>{event.priority} · {event.title}</Text>
            </View>
          ))}
        </View>
      ) : null}

      <View style={styles.workoutStack}>
        {day.workouts.length === 0 && day.activities.length === 0 ? (
          <View style={styles.restCard}>
            <Text style={styles.restLabel}>Rest / open day</Text>
          </View>
        ) : (
          day.workouts.map((workout) => (
            <WorkoutChip
              key={String(workout.id)}
              workout={workout}
              compact={compact}
              onMoveSelection={onMoveSelection}
              onOpenWorkout={onOpenWorkout}
              onOpenActivity={onOpenActivity}
            />
          ))
        )}
      </View>

      {day.activities.length ? (
        <View style={styles.activityStack}>
          {day.activities.map((activity) => (
            <ActivityChip
              key={String(activity.id)}
              activity={activity}
              compact={compact}
              onOpenActivity={onOpenActivity}
            />
          ))}
        </View>
      ) : null}
    </Pressable>
  );
}

function MonthCell({ cell, compact, moveSelection, onMoveSelection, onMoveToDay, onOpenWorkout, onOpenActivity }) {
  return (
    <Pressable onPress={() => (moveSelection ? onMoveToDay(cell.date) : undefined)} style={({ pressed }) => [styles.monthCell, !cell.inMonth && styles.monthCellMuted, moveSelection && styles.monthCellDropTarget, pressed && styles.pressed]}>
      <View style={styles.monthCellHead}>
        <Text style={[styles.monthDayNumber, !cell.inMonth && styles.monthDayMuted]}>{cell.dayNumber}</Text>
        <Text style={styles.monthLoad}>{cell.totalPlannedLoad}</Text>
      </View>
      {cell.events?.slice(0, compact ? 1 : 2).map((event) => (
        <View key={String(event.id)} style={styles.monthEventBadge}>
          <Text style={styles.monthEventText}>{event.priority}</Text>
        </View>
      ))}
      <View style={styles.monthWorkoutStack}>
        {cell.workouts.slice(0, compact ? 2 : 4).map((workout) => (
          <WorkoutChip
            key={String(workout.id)}
            workout={workout}
            compact
            onMoveSelection={onMoveSelection}
            onOpenWorkout={onOpenWorkout}
            onOpenActivity={onOpenActivity}
          />
        ))}
        {cell.workouts.length > (compact ? 2 : 4) ? (
          <Text style={styles.moreText}>+{cell.workouts.length - (compact ? 2 : 4)} more</Text>
        ) : null}
        {cell.activities.slice(0, compact ? 1 : 2).map((activity) => (
          <ActivityChip
            key={String(activity.id)}
            activity={activity}
            compact
            onOpenActivity={onOpenActivity}
          />
        ))}
        {cell.activities.length > (compact ? 1 : 2) ? (
          <Text style={styles.moreText}>+{cell.activities.length - (compact ? 1 : 2)} more activities</Text>
        ) : null}
      </View>
    </Pressable>
  );
}

function WorkoutChip({ workout, compact, onMoveSelection, onOpenWorkout, onOpenActivity }) {
  return (
    <View style={[styles.workoutCard, compact && styles.workoutCardCompact]}>
      <Pressable
        onPress={() =>
          workout.completedActivityId
            ? onOpenActivity(String(workout.completedActivityId))
            : onOpenWorkout(String(workout.id))
        }
        style={({ pressed }) => [styles.workoutCardBody, pressed && styles.pressed]}
      >
        <Text style={styles.workoutSport}>{workout.sport}</Text>
        <Text style={styles.workoutTitle} numberOfLines={compact ? 1 : 2}>{workout.title}</Text>
        {!compact ? <Text style={styles.workoutSubtitle}>{workout.zoneFocus ? `${workout.zoneFocus} · ` : ''}{workout.plannedLoad} load</Text> : null}
        <Text style={[styles.workoutStatus, workout.completedActivityId && styles.workoutCompleted]}>
          {workout.completedActivityId ? 'Completed' : workout.status}
        </Text>
      </Pressable>
      <Pressable onPress={() => onMoveSelection({ id: String(workout.id), title: workout.title })} style={({ pressed }) => [styles.moveChip, pressed && styles.pressed]}>
        <Text style={styles.moveChipLabel}>Move</Text>
      </Pressable>
    </View>
  );
}

function ActivityChip({ activity, compact, onOpenActivity }) {
  return (
    <Pressable
      onPress={() => onOpenActivity(String(activity.id))}
      style={({ pressed }) => [styles.activityCard, compact && styles.activityCardCompact, pressed && styles.pressed]}
    >
      <Text style={styles.activitySport}>{activity.sport}</Text>
      <Text style={styles.activityTitle} numberOfLines={compact ? 1 : 2}>{activity.title}</Text>
      {!compact ? (
        <Text style={styles.activitySubtitle}>
          {formatDuration(activity.durationSeconds)} · {formatDistance(activity.distanceMeters)}
        </Text>
      ) : null}
      <Text style={[styles.activityStatus, activity.isMatchedToPlannedWorkout && styles.activityMatched]}>
        {activity.isMatchedToPlannedWorkout ? 'Matched activity' : 'Imported activity'}
      </Text>
    </Pressable>
  );
}

function FilterRow({ label, options, value, onChange }) {
  return (
    <View style={styles.filterRow}>
      <Text style={styles.filterLabel}>{label}</Text>
      <ScrollView horizontal showsHorizontalScrollIndicator={false}>
        <View style={styles.filterOptions}>
          {options.map((option) => (
            <SwitchChip key={option} label={option.toUpperCase()} active={value === option} onPress={() => onChange(option)} />
          ))}
        </View>
      </ScrollView>
    </View>
  );
}

function SwitchChip({ label, active, onPress }) {
  return (
    <Pressable onPress={onPress} style={({ pressed }) => [styles.switchChip, active && styles.switchChipActive, pressed && styles.pressed]}>
      <Text style={[styles.switchLabel, active && styles.switchLabelActive]}>{label}</Text>
    </Pressable>
  );
}

function SummaryPill({ label, value }) {
  return (
    <View style={styles.summaryPill}>
      <Text style={styles.summaryLabel}>{label}</Text>
      <Text style={styles.summaryValue}>{value}</Text>
    </View>
  );
}

function filterDay(day, { sportFilter, statusFilter }) {
  const workouts = (day.workouts ?? []).filter((workout) => {
    const sportOk = sportFilter === 'All' || workout.sport === sportFilter;
    const statusValue = workout.completedActivityId ? 'Completed' : workout.status;
    const statusOk = statusFilter === 'All' || statusValue === statusFilter;
    return sportOk && statusOk;
  });

  const activities = (day.activities ?? []).filter((activity) => {
    const sportOk = sportFilter === 'All' || activity.sport === sportFilter;
    const statusValue = 'Completed';
    const statusOk = statusFilter === 'All' || statusFilter === statusValue;
    return sportOk && statusOk;
  });

  return {
    ...day,
    workouts,
    activities,
    totalPlannedLoad: workouts.reduce((sum, workout) => sum + workout.plannedLoad, 0),
  };
}

function formatDuration(totalSeconds) {
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.round((totalSeconds % 3600) / 60);
  if (hours <= 0) {
    return `${minutes} min`;
  }

  return `${hours}h ${minutes}m`;
}

function formatDistance(distanceMeters) {
  return `${(distanceMeters / 1000).toFixed(1)} km`;
}

function buildSummaryStrip(weekData, monthData, viewMode) {
  if (viewMode === 'week') {
    if (!weekData) {
      return [];
    }

    return [
      { label: 'Planned load', value: String(weekData.totalPlannedLoad) },
      { label: 'Completed', value: String(weekData.totalCompletedSessions) },
      { label: 'Days visible', value: String(weekData.days.length) },
    ];
  }

  if (!monthData) {
    return [];
  }

  return monthData.weeklySummaries.map((summary) => ({
    label: summary.label,
    value: `${summary.plannedLoad} load`,
  }));
}

function formatSelectedDayLabel(dateString) {
  return new Date(`${dateString}T00:00:00Z`).toLocaleDateString(undefined, {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    timeZone: 'UTC',
  });
}

const styles = StyleSheet.create({
  topStack: {
    gap: 16,
  },
  switchRow: {
    flexDirection: 'row',
    gap: 8,
  },
  filterRow: {
    gap: 8,
    marginTop: 12,
  },
  filterLabel: {
    color: '#9ca3af',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  filterOptions: {
    flexDirection: 'row',
    gap: 8,
  },
  switchChip: {
    backgroundColor: '#111827',
    borderRadius: 16,
    paddingHorizontal: 14,
    paddingVertical: 10,
    borderWidth: 1,
    borderColor: '#1f2937',
  },
  switchChipActive: {
    backgroundColor: '#10b981',
  },
  switchLabel: {
    color: '#9ca3af',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  switchLabelActive: {
    color: '#04130d',
  },
  navigationRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
  },
  summaryStrip: {
    flexDirection: 'row',
    gap: 10,
    marginTop: 14,
  },
  summaryPill: {
    backgroundColor: '#0f172a',
    borderRadius: 16,
    paddingHorizontal: 14,
    paddingVertical: 10,
    gap: 2,
  },
  summaryLabel: {
    color: '#6b7280',
    fontSize: 11,
    fontWeight: '700',
  },
  summaryValue: {
    color: '#ffffff',
    fontSize: 13,
    fontWeight: '700',
  },
  mobileFiltersToggle: {
    marginTop: 12,
    backgroundColor: '#0f172a',
    borderRadius: 18,
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderWidth: 1,
    borderColor: '#1f2937',
    gap: 2,
  },
  mobileFiltersLabel: {
    color: '#ffffff',
    fontSize: 13,
    fontWeight: '700',
  },
  mobileFiltersMeta: {
    color: '#9ca3af',
    fontSize: 12,
  },
  mobileFiltersPanel: {
    marginTop: 8,
  },
  moveBanner: {
    backgroundColor: '#18352d',
    borderRadius: 18,
    padding: 14,
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    alignItems: 'center',
  },
  moveBannerText: {
    color: '#d1fae5',
    fontSize: 13,
    fontWeight: '600',
    flex: 1,
  },
  bannerButton: {
    backgroundColor: '#0f172a',
    borderRadius: 999,
    paddingHorizontal: 12,
    paddingVertical: 8,
  },
  bannerButtonLabel: {
    color: '#ffffff',
    fontSize: 12,
    fontWeight: '700',
  },
  mobileAgendaStack: {
    gap: 12,
  },
  mobileSectionBody: {
    color: '#9ca3af',
    fontSize: 13,
    lineHeight: 18,
  },
  agendaDayCard: {
    backgroundColor: '#111827',
    borderRadius: 22,
    borderWidth: 1,
    borderColor: '#1f2937',
    padding: 16,
    gap: 12,
  },
  agendaDayHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'flex-start',
    gap: 12,
  },
  agendaDayTitleBlock: {
    gap: 4,
    flex: 1,
  },
  agendaDayDate: {
    color: '#ffffff',
    fontSize: 18,
    fontWeight: '700',
  },
  agendaDayLoad: {
    color: '#34d399',
    fontSize: 12,
    fontWeight: '700',
  },
  agendaMetaRow: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    flexWrap: 'wrap',
  },
  mobileWeekdayRow: {
    flexDirection: 'row',
    marginTop: 14,
    marginBottom: 8,
  },
  mobileWeekdayLabel: {
    flex: 1,
    color: '#6b7280',
    fontSize: 10,
    fontWeight: '700',
    textAlign: 'center',
  },
  mobileMonthGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 6,
  },
  mobileMonthCell: {
    width: '13.2%',
    minHeight: 50,
    backgroundColor: '#0f172a',
    borderRadius: 14,
    borderWidth: 1,
    borderColor: '#1f2937',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 2,
  },
  mobileMonthCellMuted: {
    opacity: 0.45,
  },
  mobileMonthCellSelected: {
    backgroundColor: '#10b981',
    borderColor: '#10b981',
  },
  mobileMonthCellDay: {
    color: '#ffffff',
    fontSize: 13,
    fontWeight: '700',
  },
  mobileMonthCellDaySelected: {
    color: '#04130d',
  },
  mobileMonthCellLoad: {
    color: '#34d399',
    fontSize: 10,
    fontWeight: '700',
  },
  mobileMonthCellLoadSelected: {
    color: '#053223',
  },
  weekBoard: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  weekBoardScroll: {
    flexWrap: 'nowrap',
    paddingBottom: 6,
  },
  dayColumn: {
    width: 220,
    backgroundColor: '#111827',
    borderRadius: 24,
    borderWidth: 1,
    borderColor: '#1f2937',
    padding: 16,
    gap: 12,
  },
  dayColumnCompact: {
    width: 190,
    padding: 12,
    gap: 10,
  },
  dayColumnDropTarget: {
    borderColor: '#34d399',
  },
  dayHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  dayWeekday: {
    color: '#9ca3af',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  dayDate: {
    color: '#ffffff',
    fontSize: 20,
    fontWeight: '700',
  },
  dayMeta: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 10,
  },
  dayMetaText: {
    color: '#d1d5db',
    fontSize: 12,
    fontWeight: '600',
  },
  dayWindow: {
    color: '#6b7280',
    fontSize: 12,
  },
  eventStack: {
    gap: 8,
  },
  eventBadge: {
    backgroundColor: '#1e3a34',
    borderRadius: 14,
    paddingHorizontal: 12,
    paddingVertical: 8,
  },
  eventText: {
    color: '#a7f3d0',
    fontSize: 11,
    fontWeight: '700',
  },
  workoutStack: {
    gap: 10,
  },
  activityStack: {
    gap: 8,
  },
  restCard: {
    backgroundColor: '#0f172a',
    borderRadius: 18,
    padding: 14,
  },
  restLabel: {
    color: '#9ca3af',
    fontSize: 13,
    fontWeight: '600',
  },
  workoutCard: {
    backgroundColor: '#0f172a',
    borderRadius: 18,
    padding: 10,
    gap: 8,
    borderWidth: 1,
    borderColor: '#111827',
  },
  workoutCardCompact: {
    padding: 8,
    gap: 6,
  },
  workoutCardBody: {
    gap: 4,
  },
  workoutSport: {
    color: '#34d399',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  workoutTitle: {
    color: '#ffffff',
    fontSize: 13,
    fontWeight: '700',
  },
  workoutSubtitle: {
    color: '#9ca3af',
    fontSize: 12,
  },
  workoutStatus: {
    color: '#f59e0b',
    fontSize: 12,
    fontWeight: '700',
  },
  workoutCompleted: {
    color: '#34d399',
  },
  moveChip: {
    alignSelf: 'flex-start',
    backgroundColor: '#1f2937',
    borderRadius: 999,
    paddingHorizontal: 10,
    paddingVertical: 6,
  },
  moveChipLabel: {
    color: '#d1d5db',
    fontSize: 11,
    fontWeight: '700',
  },
  activityCard: {
    backgroundColor: '#162033',
    borderRadius: 18,
    padding: 10,
    gap: 4,
    borderWidth: 1,
    borderColor: '#22304b',
  },
  activityCardCompact: {
    padding: 8,
  },
  activitySport: {
    color: '#93c5fd',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  activityTitle: {
    color: '#eff6ff',
    fontSize: 13,
    fontWeight: '700',
  },
  activitySubtitle: {
    color: '#bfdbfe',
    fontSize: 12,
  },
  activityStatus: {
    color: '#93c5fd',
    fontSize: 11,
    fontWeight: '700',
  },
  activityMatched: {
    color: '#34d399',
  },
  monthShell: {
    gap: 12,
  },
  weekdayRow: {
    flexDirection: 'row',
    gap: 8,
  },
  weekdayLabel: {
    flex: 1,
    color: '#6b7280',
    fontSize: 11,
    fontWeight: '700',
    textAlign: 'center',
  },
  monthGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  monthCell: {
    width: '13.3%',
    minWidth: 120,
    backgroundColor: '#111827',
    borderRadius: 18,
    borderWidth: 1,
    borderColor: '#1f2937',
    padding: 10,
    gap: 8,
  },
  monthCellMuted: {
    opacity: 0.55,
  },
  monthCellDropTarget: {
    borderColor: '#34d399',
  },
  monthCellHead: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  monthDayNumber: {
    color: '#ffffff',
    fontSize: 16,
    fontWeight: '700',
  },
  monthDayMuted: {
    color: '#6b7280',
  },
  monthLoad: {
    color: '#34d399',
    fontSize: 11,
    fontWeight: '700',
  },
  monthEventBadge: {
    backgroundColor: '#1e3a34',
    alignSelf: 'flex-start',
    borderRadius: 999,
    paddingHorizontal: 8,
    paddingVertical: 4,
  },
  monthEventText: {
    color: '#a7f3d0',
    fontSize: 10,
    fontWeight: '700',
  },
  monthWorkoutStack: {
    gap: 6,
  },
  moreText: {
    color: '#6b7280',
    fontSize: 11,
    fontWeight: '700',
  },
  pressed: {
    opacity: 0.85,
  },
});

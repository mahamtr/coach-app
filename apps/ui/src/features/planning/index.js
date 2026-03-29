import React from 'react';
import { planningApi } from '../../lib/api/planningApi';
import { analyticsApi } from '../../lib/api/analyticsApi';
import { ErrorState, LinkRow, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, StatusPill, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';
import { MetricChart } from '../shared/metricChart';

export function PlanningScreen({ onOpenWorkout }) {
  const planningState = useAsyncData(() => planningApi.getWeek(), []);
  const analyticsState = useAsyncData(() => analyticsApi.getSnapshots(), []);

  if (planningState.loading || analyticsState.loading) return <Screen><LoadingState label="Loading plan review" /></Screen>;
  if (planningState.error) return <Screen><ErrorState title="Plan review failed to load" error={planningState.error} onRetry={planningState.reload} /></Screen>;
  if (analyticsState.error) return <Screen><ErrorState title="Planning trend failed to load" error={analyticsState.error} onRetry={analyticsState.reload} /></Screen>;

  const data = planningState.data;
  const chartPoints = buildPlanningTrend(analyticsState.data, data.workouts);
  const futureStartIndex = chartPoints.findIndex((point) => point.future);

  return (
    <Screen>
      <SectionCard eyebrow="WEEKLY PLAN REVIEW" title={`Draft v${data.current.version}`} right={<StatusPill label={data.current.status} />}>
        <SecondaryRow label="Summary" value={data.current.summary} />
        <SecondaryRow label="Rationale" value={data.current.rationale} />
        <SecondaryRow label="Planned load" value={String(data.current.plannedLoad)} valueTone="accent" />
      </SectionCard>

      <SectionCard eyebrow="TREND TO PLAN" title="Projected CTL / ATL / TSB">
        <MetricChart
          title="Historical plus future planning load"
          subtitle="Projected days are shown in lighter color."
          points={chartPoints}
          futureStartIndex={futureStartIndex === -1 ? null : futureStartIndex}
        />
      </SectionCard>

      <SectionCard eyebrow="ACTIONS" title="Adjust or approve">
        <View style={uiStyles.actions}>
          <PrimaryButton label="Regenerate" onPress={async () => { await planningApi.regenerateWeek(); planningState.reload(); analyticsState.reload(); }} tone="muted" />
          <PrimaryButton label="Approve plan" onPress={async () => { await planningApi.approveWeek(); planningState.reload(); }} />
          <PrimaryButton label="Adjust load to 610" onPress={async () => { await planningApi.adjustLoad(610); planningState.reload(); analyticsState.reload(); }} tone="muted" />
        </View>
      </SectionCard>

      <SectionCard eyebrow="PLAN WORKOUTS" title="Current draft">
        {data.workouts.map((workout) => (
          <LinkRow
            key={String(workout.id)}
            title={`${workout.title} · ${workout.sport}`}
            subtitle={`${workout.plannedLoad} load · ${workout.status} · ${workout.publishingState}`}
            onPress={() => onOpenWorkout(String(workout.id))}
          />
        ))}
      </SectionCard>

      <SectionCard eyebrow="VERSIONS" title="Plan history">
        {data.versions.map((version) => (
          <SecondaryRow
            key={String(version.id)}
            label={`v${version.version}${version.isCurrent ? ' current' : ''}`}
            value={`${version.status} · ${version.plannedLoad} load`}
          />
        ))}
      </SectionCard>
    </Screen>
  );
}

function buildPlanningTrend(snapshots, workouts) {
  const historical = snapshots.slice(-10).map((row) => ({
    label: row.day.slice(5),
    ctl: row.fitness,
    atl: row.fatigue,
    tsb: row.form,
    future: false,
  }));

  const groupedLoads = workouts.reduce((accumulator, workout) => {
    const key = workout.scheduledUtc.slice(5, 10);
    accumulator[key] = (accumulator[key] ?? 0) + workout.plannedLoad;
    return accumulator;
  }, {});

  let ctl = historical[historical.length - 1]?.ctl ?? 0;
  let atl = historical[historical.length - 1]?.atl ?? 0;

  const future = Object.entries(groupedLoads)
    .sort(([left], [right]) => left.localeCompare(right))
    .map(([label, load]) => {
      ctl = ctl + (load - ctl) / 42;
      atl = atl + (load - atl) / 7;
      const tsb = ctl - atl;

      return {
        label,
        ctl: Math.round(ctl),
        atl: Math.round(atl),
        tsb: Math.round(tsb),
        future: true,
      };
    });

  return [...historical, ...future];
}

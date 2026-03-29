import React from 'react';
import { activitiesApi } from '../../lib/api/activitiesApi';
import { ErrorState, LoadingState, Screen, SectionCard, SecondaryRow, StatusPill } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';

export function ActivityDetailScreen({ activityId }) {
  const { data, loading, error, reload } = useAsyncData(() => activitiesApi.getActivity(activityId), [activityId]);

  if (loading) return <Screen><LoadingState label="Loading activity detail" /></Screen>;
  if (error) return <Screen><ErrorState title="Activity detail failed to load" error={error} onRetry={reload} /></Screen>;

  return (
    <Screen>
      <SectionCard eyebrow="ACTIVITY DETAIL" title={data.title} right={<StatusPill label={data.sport} tone="accent" />}>
        <SecondaryRow label="Started" value={new Date(data.startedUtc).toLocaleString()} />
        <SecondaryRow label="Duration" value={`${Math.round(data.durationSeconds / 60)} min`} />
        <SecondaryRow label="Distance" value={`${(data.distanceMeters / 1000).toFixed(1)} km`} />
        <SecondaryRow label="TSS" value={String(data.trainingStressScore || '--')} valueTone="accent" />
        <SecondaryRow label="Avg HR" value={String(data.averageHeartRate || '--')} />
        <SecondaryRow label="Avg power" value={data.averagePowerWatts ? `${data.averagePowerWatts} W` : '--'} />
        <SecondaryRow label="Cadence" value={data.averageCadence ? `${data.averageCadence}` : '--'} />
        <SecondaryRow label="Elevation" value={`${data.elevationGainMeters} m`} />
      </SectionCard>

      <SectionCard eyebrow="PLANNED VS ACTUAL" title="Compliance summary">
        <SecondaryRow label="Weather" value={data.weatherSummary} />
        <SecondaryRow label="Execution" value={data.complianceSummary} />
      </SectionCard>

      <SectionCard eyebrow="NOTES" title="Attached notes">
        {data.notes.map((note) => (
          <SecondaryRow key={String(note.id)} label={note.provenance} value={note.content} />
        ))}
      </SectionCard>
    </Screen>
  );
}

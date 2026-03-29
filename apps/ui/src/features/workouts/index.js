import React, { useMemo } from 'react';
import { View } from 'react-native';
import { workoutsApi } from '../../lib/api/workoutsApi';
import { ErrorState, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, StatusPill, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';

export function WorkoutDetailScreen({ workoutId }) {
  const { data, loading, error, reload } = useAsyncData(() => workoutsApi.getWorkout(workoutId), [workoutId]);

  const nextDate = useMemo(() => {
    if (!data) return null;
    const date = new Date(data.scheduledUtc);
    date.setUTCDate(date.getUTCDate() + 1);
    return date.toISOString().slice(0, 10);
  }, [data]);

  if (loading) return <Screen><LoadingState label="Loading workout detail" /></Screen>;
  if (error) return <Screen><ErrorState title="Workout detail failed to load" error={error} onRetry={reload} /></Screen>;

  return (
    <Screen>
      <SectionCard eyebrow="WORKOUT DETAIL" title={data.title} right={<StatusPill label={data.status} />}>
        <SecondaryRow label="Sport" value={data.sport} />
        <SecondaryRow label="Scheduled" value={new Date(data.scheduledUtc).toLocaleString()} />
        <SecondaryRow label="Duration" value={`${Math.round(data.durationSeconds / 60)} min`} />
        <SecondaryRow label="Planned load" value={String(data.plannedLoad)} valueTone="accent" />
        <SecondaryRow label="Zone focus" value={data.zoneFocus} />
        <SecondaryRow label="Publishing" value={data.publishingState} />
      </SectionCard>

      <SectionCard eyebrow="COACH NOTES" title="Execution brief">
        <TextBody>{data.brief}</TextBody>
        {data.notes?.length ? null : <TextBody>No structured notes available.</TextBody>}
        {data.notes.map((note) => (
          <TextBody key={String(note.id)}>{note.content}</TextBody>
        ))}
      </SectionCard>

      <SectionCard eyebrow="ACTIONS" title="Manage workout">
        <View style={uiStyles.actions}>
          <PrimaryButton label="Push to Garmin" onPress={async () => { await workoutsApi.publishWorkout(workoutId); reload(); }} />
          <PrimaryButton label="Move +1 day" tone="muted" onPress={async () => { await workoutsApi.moveWorkout(workoutId, nextDate); reload(); }} />
        </View>
      </SectionCard>
    </Screen>
  );
}

function TextBody({ children }) {
  return <SecondaryRow label="Note" value={children} />;
}

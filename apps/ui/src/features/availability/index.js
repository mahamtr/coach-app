import React from 'react';
import { availabilityApi } from '../../lib/api/availabilityApi';
import { ErrorState, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';

export function AvailabilityScreen() {
  const { data, loading, error, reload } = useAsyncData(() => availabilityApi.getAvailability(), []);

  if (loading) return <Screen><LoadingState label="Loading availability" /></Screen>;
  if (error) return <Screen><ErrorState title="Availability failed to load" error={error} onRetry={reload} /></Screen>;

  const expandTuesday = async () => {
    const block = data.availability.find((entry) => entry.dayOfWeek === 'Tuesday') || data.availability[0];
    await availabilityApi.updateBlock(block.id, block.availableMinutes + 15, block.windowLabel);
    reload();
  };

  return (
    <Screen>
      <SectionCard eyebrow="AVAILABILITY" title="Weekly training windows">
        {data.availability.map((entry) => (
          <SecondaryRow
            key={String(entry.id)}
            label={`${entry.dayOfWeek} · ${entry.windowLabel}`}
            value={`${entry.availableMinutes} min`}
          />
        ))}
        <View style={uiStyles.actions}>
          <PrimaryButton label="Add 15 min Tuesday" onPress={expandTuesday} tone="muted" />
        </View>
      </SectionCard>

      <SectionCard eyebrow="CONSTRAINTS" title="Planning notes">
        {data.constraints.map((note) => (
          <SecondaryRow key={String(note.id)} label={`${note.category} · ${note.severity}`} value={note.content} />
        ))}
      </SectionCard>
    </Screen>
  );
}

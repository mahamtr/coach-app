import React from 'react';
import { connectorsApi } from '../../lib/api/connectorsApi';
import { ErrorState, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';

export function ConnectorsScreen() {
  const { data, loading, error, reload } = useAsyncData(() => connectorsApi.getConnectors(), []);

  if (loading) return <Screen><LoadingState label="Loading connectors" /></Screen>;
  if (error) return <Screen><ErrorState title="Connectors failed to load" error={error} onRetry={reload} /></Screen>;

  const retryLatest = async () => {
    const latest = data.publishing.find((job) => job.status !== 'Published') || data.publishing[0];
    if (!latest) return;
    await connectorsApi.retryPublishing(latest.id);
    reload();
  };

  return (
    <Screen>
      <SectionCard eyebrow="CONNECTORS" title="Garmin primary, nutrition-ready">
        {data.connectors.map((connector) => (
          <SecondaryRow
            key={String(connector.id)}
            label={`${connector.connector} · ${connector.status}`}
            value={`${connector.lastSuccessfulSyncUtc ? new Date(connector.lastSuccessfulSyncUtc).toLocaleString() : 'No successful sync yet'} · ${connector.capabilitySummary}`}
          />
        ))}
        <View style={uiStyles.actions}>
          <PrimaryButton label="Run sync" onPress={async () => { await connectorsApi.sync(); reload(); }} />
        </View>
      </SectionCard>

      <SectionCard eyebrow="PUBLISHING" title="Simulated Garmin publishing">
        {data.publishing.map((job) => (
          <SecondaryRow
            key={String(job.id)}
            label={`${job.artifactType} · ${job.status}`}
            value={`${job.attemptCount} attempts · ${job.lastMessage}`}
          />
        ))}
        <View style={uiStyles.actions}>
          <PrimaryButton label="Retry latest job" onPress={retryLatest} tone="muted" />
        </View>
      </SectionCard>
    </Screen>
  );
}

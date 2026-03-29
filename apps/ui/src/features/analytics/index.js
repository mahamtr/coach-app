import React from 'react';
import { analyticsApi } from '../../lib/api/analyticsApi';
import { ErrorState, LoadingState, MetricTile, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';
import { MetricChart } from '../shared/metricChart';

export function AnalyticsScreen() {
  const snapshotsState = useAsyncData(() => analyticsApi.getSnapshots(), []);
  const summaryState = useAsyncData(() => analyticsApi.getSummary(), []);

  if (snapshotsState.loading || summaryState.loading) {
    return <Screen><LoadingState label="Loading analytics" /></Screen>;
  }
  if (snapshotsState.error) {
    return <Screen><ErrorState title="Analytics failed to load" error={snapshotsState.error} onRetry={snapshotsState.reload} /></Screen>;
  }
  if (summaryState.error) {
    return <Screen><ErrorState title="Analytics summary failed to load" error={summaryState.error} onRetry={summaryState.reload} /></Screen>;
  }

  const latest = snapshotsState.data[snapshotsState.data.length - 1];
  const chartPoints = snapshotsState.data.map((row) => ({
    label: row.day.slice(5),
    ctl: row.fitness,
    atl: row.fatigue,
    tsb: row.form,
  }));

  return (
    <Screen>
      <SectionCard eyebrow="DETERMINISTIC ANALYTICS" title="Load & Recovery">
        <View style={uiStyles.splitGrid}>
          <View style={uiStyles.splitItem}>
            <MetricTile label="CTL" value={String(latest.fitness)} detail="Fitness rising steadily" />
          </View>
          <View style={uiStyles.splitItem}>
            <MetricTile label="ATL" value={String(latest.fatigue)} detail="Watch current fatigue" />
          </View>
          <View style={uiStyles.splitItem}>
            <MetricTile label="TSB" value={String(latest.form)} detail="Freshness / form" />
          </View>
          <View style={uiStyles.splitItem}>
            <MetricTile label="Readiness" value={String(latest.readiness)} detail="Recovery context" />
          </View>
        </View>
      </SectionCard>

      <SectionCard eyebrow="TREND" title="CTL / ATL / TSB">
        <MetricChart
          title="TrainingPeaks-style load model"
          subtitle="Tap any point to inspect the exact deterministic model state."
          points={chartPoints}
        />
        <SecondaryRow label="Load" value={`${latest.plannedLoad} planned · ${latest.completedLoad} completed`} />
      </SectionCard>

      <SectionCard eyebrow="ANALYSIS NOTE" title="Deterministic summary">
        <SecondaryRow label="Insight" value={summaryState.data.headline} />
        <SecondaryRow label="Legend" value="CTL = Fitness · ATL = Fatigue · TSB = Form" />
      </SectionCard>
    </Screen>
  );
}

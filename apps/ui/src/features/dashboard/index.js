import React from 'react';
import { Text, View } from 'react-native';
import { dashboardApi } from '../../lib/api/dashboardApi';
import { SectionCard, MetricTile, LoadingState, ErrorState, LinkRow, Screen, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';

export function DashboardScreen({ onOpenWorkout, onOpenPlanning, onOpenConnectors }) {
  const { data, loading, error, reload } = useAsyncData(() => dashboardApi.getDashboard(), []);

  if (loading) return <Screen><LoadingState label="Loading dashboard" /></Screen>;
  if (error) return <Screen><ErrorState title="Dashboard failed to load" error={error} onRetry={reload} /></Screen>;

  return (
    <Screen>
      <SectionCard eyebrow="COACH APP" title="Athlete Dashboard">
        <View style={uiStyles.stack}>
          <Text style={uiStyles.heroTitle}>{data.hero.title}</Text>
          <Text style={uiStyles.heroMeta}>{data.hero.meta}</Text>
        </View>
      </SectionCard>

      <View style={uiStyles.splitGrid}>
        {data.metrics.map((metric) => (
          <View key={metric.key} style={uiStyles.splitItem}>
            <MetricTile label={metric.label} value={metric.value} detail={metric.detail} />
          </View>
        ))}
      </View>

      <View style={uiStyles.splitGrid}>
        <View style={uiStyles.splitItem}>
          <SectionCard eyebrow="CURRENT PLAN" title={`Draft v${data.plan.version}`}>
            <Text style={uiStyles.body}>{data.plan.summary}</Text>
            <LinkRow
              title={`Planned load ${data.plan.plannedLoad}`}
              subtitle={data.plan.isApproved ? 'Approved and ready to publish' : 'Review, adjust, or approve this week'}
              onPress={onOpenPlanning}
            />
          </SectionCard>
        </View>
        <View style={uiStyles.splitItem}>
          <SectionCard eyebrow="CONNECTOR STATUS" title="Garmin connected">
            <Text style={uiStyles.body}>
              Last sync {new Date(data.connector.lastSuccessfulSyncUtc).toLocaleString()}.
            </Text>
            <LinkRow
              title="Sync health and publishing jobs"
              subtitle={data.connector.capabilitySummary}
              onPress={onOpenConnectors}
            />
          </SectionCard>
        </View>
      </View>

      <SectionCard eyebrow="UPCOMING" title="Current week">
        <View style={uiStyles.stack}>
          {data.upcoming.map((workout) => (
            <LinkRow
              key={String(workout.id)}
              title={`${workout.title} · ${workout.sport}`}
              subtitle={`${new Date(workout.scheduledUtc).toLocaleDateString()} · ${workout.plannedLoad} load · ${workout.publishingState}`}
              onPress={() => onOpenWorkout(String(workout.id))}
            />
          ))}
        </View>
      </SectionCard>
    </Screen>
  );
}

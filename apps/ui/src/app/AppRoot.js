import React, { useMemo, useState } from 'react';
import { StatusBar } from 'expo-status-bar';
import { Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { DashboardScreen } from '../features/dashboard';
import { CalendarScreen } from '../features/calendar';
import { WorkoutDetailScreen } from '../features/workouts';
import { ActivityDetailScreen } from '../features/activities';
import { AnalyticsScreen } from '../features/analytics';
import { PlanningScreen } from '../features/planning';
import { ChatScreen } from '../features/chat';
import { GoalsScreen } from '../features/goals';
import { AvailabilityScreen } from '../features/availability';
import { ConnectorsScreen } from '../features/connectors';
import { ProfileScreen } from '../features/profile';
import { MoreScreen } from '../features/more';

const desktopNavItems = [
  { key: 'dashboard', label: 'Dashboard', shortLabel: 'Home' },
  { key: 'calendar', label: 'Calendar', shortLabel: 'Calendar' },
  { key: 'analytics', label: 'Analytics', shortLabel: 'Metrics' },
  { key: 'planning', label: 'Plan Review', shortLabel: 'Plan' },
  { key: 'chat', label: 'Chat', shortLabel: 'Chat' },
  { key: 'goals', label: 'Goals & Events', shortLabel: 'Goals' },
  { key: 'availability', label: 'Availability', shortLabel: 'Avail' },
  { key: 'connectors', label: 'Connectors', shortLabel: 'Sync' },
  { key: 'profile', label: 'Profile', shortLabel: 'Me' },
];

const mobilePrimaryNavItems = [
  { key: 'dashboard', label: 'Home' },
  { key: 'calendar', label: 'Calendar' },
  { key: 'chat', label: 'Chat' },
  { key: 'planning', label: 'Plan' },
  { key: 'more', label: 'More' },
];

const moreNavItems = [
  { key: 'analytics', label: 'Analytics', subtitle: 'Training load, trends, and readiness snapshots' },
  { key: 'goals', label: 'Goals & Events', subtitle: 'Season objectives, races, and progression targets' },
  { key: 'availability', label: 'Availability', subtitle: 'Training windows and weekly constraints' },
  { key: 'connectors', label: 'Connectors', subtitle: 'Sync health, publishing, and Garmin status' },
  { key: 'profile', label: 'Profile', subtitle: 'Athlete settings and personal context' },
];

export default function AppRoot() {
  const { width } = useWindowDimensions();
  const [route, setRoute] = useState({ name: 'dashboard' });
  const isWide = width >= 1100;

  const content = useMemo(() => {
    if (route.name === 'workoutDetail') {
      return <WorkoutDetailScreen workoutId={route.workoutId} />;
    }
    if (route.name === 'activityDetail') {
      return <ActivityDetailScreen activityId={route.activityId} />;
    }

    switch (route.name) {
      case 'dashboard':
        return (
          <DashboardScreen
            onOpenWorkout={(workoutId) => setRoute({ name: 'workoutDetail', workoutId })}
            onOpenPlanning={() => setRoute({ name: 'planning' })}
            onOpenConnectors={() => setRoute({ name: 'connectors' })}
          />
        );
      case 'calendar':
        return (
          <CalendarScreen
            onOpenWorkout={(workoutId) => setRoute({ name: 'workoutDetail', workoutId })}
            onOpenActivity={(activityId) => setRoute({ name: 'activityDetail', activityId })}
          />
        );
      case 'analytics':
        return <AnalyticsScreen />;
      case 'planning':
        return <PlanningScreen onOpenWorkout={(workoutId) => setRoute({ name: 'workoutDetail', workoutId })} />;
      case 'chat':
        return <ChatScreen />;
      case 'goals':
        return <GoalsScreen />;
      case 'availability':
        return <AvailabilityScreen />;
      case 'connectors':
        return <ConnectorsScreen />;
      case 'profile':
        return <ProfileScreen />;
      case 'more':
        return <MoreScreen items={moreNavItems} onNavigate={(name) => setRoute({ name })} />;
      default:
        return <DashboardScreen onOpenWorkout={(workoutId) => setRoute({ name: 'workoutDetail', workoutId })} onOpenPlanning={() => setRoute({ name: 'planning' })} onOpenConnectors={() => setRoute({ name: 'connectors' })} />;
    }
  }, [route]);

  return (
    <View style={styles.root}>
      <StatusBar style="light" />
      {isWide ? (
        <View style={styles.desktopLayout}>
          <NavRail route={route} onNavigate={setRoute} />
          <View style={styles.content}>{content}</View>
        </View>
      ) : (
        <View style={styles.mobileLayout}>
          <MobileHeader route={route} onNavigate={setRoute} />
          <View style={styles.content}>{content}</View>
          <NavTabs route={route} onNavigate={setRoute} />
        </View>
      )}
    </View>
  );
}

function MobileHeader({ route, onNavigate }) {
  const title = getRouteTitle(route);
  const showBack = route.name === 'workoutDetail' || route.name === 'activityDetail';

  return (
    <View style={styles.mobileHeader}>
      <View>
        <Text style={styles.mobileEyebrow}>COACH APP</Text>
        <Text style={styles.mobileTitle}>{title}</Text>
      </View>
      {showBack ? (
        <Pressable onPress={() => onNavigate({ name: 'calendar' })} style={({ pressed }) => [styles.mobileBackButton, pressed && styles.navPressed]}>
          <Text style={styles.mobileBackLabel}>Back</Text>
        </Pressable>
      ) : null}
    </View>
  );
}

function NavRail({ route, onNavigate }) {
  return (
    <View style={styles.rail}>
      <Text style={styles.railTitle}>COACH APP</Text>
      <Text style={styles.railSubtitle}>Serious planning and analytics, with deterministic AI seams.</Text>
      <View style={styles.navStack}>
        {desktopNavItems.map((item) => (
          <NavButton
            key={item.key}
            active={route.name === item.key}
            label={item.label}
            onPress={() => onNavigate({ name: item.key })}
          />
        ))}
      </View>
      {(route.name === 'workoutDetail' || route.name === 'activityDetail') ? (
        <NavButton active label="Back to Calendar" onPress={() => onNavigate({ name: 'calendar' })} />
      ) : null}
    </View>
  );
}

function NavTabs({ route, onNavigate }) {
  const activeKey = getMobileActiveNavKey(route);

  return (
    <View style={styles.tabs} accessibilityRole="tablist">
      {mobilePrimaryNavItems.map((item) => (
        <NavButton
          key={item.key}
          compact
          active={activeKey === item.key}
          label={item.label}
          onPress={() => onNavigate({ name: item.key })}
        />
      ))}
    </View>
  );
}

function NavButton({ label, active, onPress, compact = false }) {
  return (
    <Pressable
      accessibilityRole={compact ? 'tab' : 'button'}
      accessibilityState={compact ? { selected: active } : undefined}
      aria-selected={compact ? active : undefined}
      onPress={onPress}
      style={({ pressed }) => [styles.navButton, active && styles.navButtonActive, compact && styles.navButtonCompact, pressed && styles.navPressed]}
    >
      <Text numberOfLines={1} style={[styles.navLabel, active && styles.navLabelActive, compact && styles.navLabelCompact]}>{label}</Text>
    </Pressable>
  );
}

function getMobileActiveNavKey(route) {
  if (['analytics', 'goals', 'availability', 'connectors', 'profile', 'more'].includes(route.name)) {
    return 'more';
  }

  if (['workoutDetail', 'activityDetail'].includes(route.name)) {
    return 'calendar';
  }

  return route.name;
}

function getRouteTitle(route) {
  if (route.name === 'workoutDetail') {
    return 'Workout Detail';
  }

  if (route.name === 'activityDetail') {
    return 'Activity Detail';
  }

  if (route.name === 'more') {
    return 'More';
  }

  return desktopNavItems.find((item) => item.key === route.name)?.label ?? 'Coach App';
}

const styles = StyleSheet.create({
  root: {
    flex: 1,
    backgroundColor: '#030712',
  },
  desktopLayout: {
    flex: 1,
    flexDirection: 'row',
  },
  mobileLayout: {
    flex: 1,
  },
  mobileHeader: {
    paddingHorizontal: 16,
    paddingTop: 14,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderBottomColor: '#111827',
    backgroundColor: '#08111f',
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 12,
  },
  mobileEyebrow: {
    color: '#6b7280',
    fontSize: 10,
    fontWeight: '700',
    letterSpacing: 0.8,
  },
  mobileTitle: {
    color: '#ffffff',
    fontSize: 20,
    fontWeight: '700',
    marginTop: 4,
  },
  mobileBackButton: {
    backgroundColor: '#0f172a',
    borderRadius: 999,
    paddingHorizontal: 14,
    paddingVertical: 10,
  },
  mobileBackLabel: {
    color: '#d1d5db',
    fontSize: 12,
    fontWeight: '700',
  },
  rail: {
    width: 280,
    backgroundColor: '#08111f',
    borderRightWidth: 1,
    borderRightColor: '#111827',
    padding: 20,
    gap: 16,
  },
  railTitle: {
    color: '#fff',
    fontSize: 28,
    fontWeight: '700',
  },
  railSubtitle: {
    color: '#9ca3af',
    fontSize: 13,
    lineHeight: 18,
  },
  navStack: {
    gap: 8,
  },
  navButton: {
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderRadius: 18,
    backgroundColor: '#0f172a',
  },
  navButtonActive: {
    backgroundColor: '#10b981',
  },
  navButtonCompact: {
    flex: 1,
    minWidth: 0,
    alignItems: 'center',
    justifyContent: 'center',
    paddingHorizontal: 8,
    paddingVertical: 12,
    borderRadius: 16,
  },
  navLabel: {
    color: '#d1d5db',
    fontSize: 14,
    fontWeight: '600',
  },
  navLabelActive: {
    color: '#04130d',
  },
  navLabelCompact: {
    textAlign: 'center',
    fontSize: 12,
  },
  navPressed: {
    opacity: 0.85,
  },
  content: {
    flex: 1,
  },
  tabs: {
    flexDirection: 'row',
    gap: 8,
    borderTopWidth: 1,
    borderTopColor: '#111827',
    backgroundColor: '#08111f',
    paddingHorizontal: 12,
    paddingVertical: 12,
  },
});

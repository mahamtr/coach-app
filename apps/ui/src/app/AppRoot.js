import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { StatusBar } from 'expo-status-bar';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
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
import { AuthScreen, SessionBootstrapScreen } from '../features/auth';
import { ConnectorSelectionScreen, GarminAuthScreen, InitialSyncScreen } from '../features/onboarding';
import { authApi } from '../lib/api/authApi';
import { apiClient } from '../lib/api/apiClient';
import { clearStoredAccessToken, getStoredAccessToken, setStoredAccessToken } from '../lib/auth/sessionStore';
import { connectorsApi } from '../lib/api/connectorsApi';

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

const INITIAL_ROUTE = { name: 'dashboard' };

export default function AppRoot() {
  const [route, setRoute] = useState(INITIAL_ROUTE);
  const [authMode, setAuthMode] = useState('login');
  const [bootstrapState, setBootstrapState] = useState({ phase: 'bootstrapping' });
  const [authPending, setAuthPending] = useState(false);
  const [authError, setAuthError] = useState(null);
  const [garminStep, setGarminStep] = useState('credentials');
  const [garminPending, setGarminPending] = useState(false);
  const [garminError, setGarminError] = useState(null);
  const [connectorsState, setConnectorsState] = useState({ data: null, loading: false, error: null });
  const [syncAutoStart, setSyncAutoStart] = useState(false);

  const loadSession = useCallback(async () => {
    setBootstrapState({ phase: 'bootstrapping' });
    const token = await getStoredAccessToken();
    if (!token) {
      apiClient.setAccessToken(null);
      setBootstrapState({ phase: 'unauthenticated' });
      return;
    }

    apiClient.setAccessToken(token);

    try {
      const currentUser = await authApi.me();
      const connectors = await connectorsApi.getConnectors().catch(() => ({ connectors: [], publishing: [] }));
      setConnectorsState({ data: connectors, loading: false, error: null });
      setBootstrapState({ phase: determinePhase(currentUser, connectors), token, currentUser });
    }
    catch (error) {
      await clearStoredAccessToken();
      apiClient.setAccessToken(null);
      setBootstrapState({ phase: 'unauthenticated' });
    }
  }, []);

  useEffect(() => {
    loadSession();
  }, [loadSession]);

  useEffect(() => {
    if (bootstrapState.phase !== 'syncing') {
      return undefined;
    }

    const interval = setInterval(async () => {
      try {
        const currentUser = await authApi.me();
        const connectors = await connectorsApi.getConnectors();
        setConnectorsState({ data: connectors, loading: false, error: null });
        const nextPhase = determinePhase(currentUser, connectors);
        setBootstrapState((current) => ({ ...current, currentUser, phase: nextPhase }));
        if (nextPhase !== 'syncing') {
          setSyncAutoStart(false);
        }
      }
      catch (error) {
        setConnectorsState((current) => ({ ...current, error }));
      }
    }, 2000);

    return () => clearInterval(interval);
  }, [bootstrapState]);

  const refreshConnectors = useCallback(async () => {
    setConnectorsState((current) => ({ ...current, loading: true, error: null }));
    try {
      const data = await connectorsApi.getConnectors();
      setConnectorsState({ data, loading: false, error: null });
      return data;
    }
    catch (error) {
      setConnectorsState({ data: null, loading: false, error });
      throw error;
    }
  }, []);

  const handleAuthResult = useCallback(async (result) => {
    apiClient.setAccessToken(result.accessToken);
    await setStoredAccessToken(result.accessToken);
    const currentUser = await authApi.me();
    const connectors = await connectorsApi.getConnectors().catch(() => ({ connectors: [], publishing: [] }));
    setConnectorsState({ data: connectors, loading: false, error: null });
    setBootstrapState({ phase: determinePhase(currentUser, connectors), token: result.accessToken, currentUser });
  }, []);

  const handleSignUp = useCallback(async (email, password) => {
    setAuthPending(true);
    setAuthError(null);
    try {
      const result = await authApi.signUp(email, password);
      await handleAuthResult(result);
    }
    catch (error) {
      setAuthError(error);
    }
    finally {
      setAuthPending(false);
    }
  }, [handleAuthResult]);

  const handleLogin = useCallback(async (email, password) => {
    setAuthPending(true);
    setAuthError(null);
    try {
      const result = await authApi.login(email, password);
      await handleAuthResult(result);
    }
    catch (error) {
      setAuthError(error);
    }
    finally {
      setAuthPending(false);
    }
  }, [handleAuthResult]);

  const handleGarminCredentials = useCallback(async (email, password) => {
    setGarminPending(true);
    setGarminError(null);
    try {
      const result = await connectorsApi.loginGarmin(email, password);
      if (result.requiresMfa) {
        setGarminStep('mfa');
        return;
      }

      const currentUser = await authApi.me();
      const connectors = await refreshConnectors();
      setSyncAutoStart(true);
      setBootstrapState((current) => ({
        ...current,
        currentUser,
        phase: determinePhase(currentUser, connectors),
      }));
    }
    catch (error) {
      setGarminError(error);
    }
    finally {
      setGarminPending(false);
    }
  }, [refreshConnectors]);

  const handleGarminMfa = useCallback(async (code) => {
    setGarminPending(true);
    setGarminError(null);
    try {
      await connectorsApi.completeGarminMfa(code);
      const currentUser = await authApi.me();
      const connectors = await refreshConnectors();
      setSyncAutoStart(true);
      setBootstrapState((current) => ({
        ...current,
        currentUser,
        phase: determinePhase(currentUser, connectors),
      }));
    }
    catch (error) {
      setGarminError(error);
    }
    finally {
      setGarminPending(false);
    }
  }, [refreshConnectors]);

  const startBackfill = useCallback(async () => {
    setConnectorsState((current) => ({ ...current, loading: true, error: null }));
    try {
      const request = connectorsApi.backfill();
      refreshConnectors().catch(() => null);
      await request;
      const latest = await refreshConnectors();
      const currentUser = await authApi.me();
      const nextPhase = determinePhase(currentUser, latest);
      setBootstrapState((current) => ({ ...current, currentUser, phase: nextPhase }));
      if (nextPhase !== 'syncing') {
        setSyncAutoStart(false);
      }
    }
    catch (error) {
      setConnectorsState((current) => ({ ...current, loading: false, error }));
      throw error;
    }
  }, [refreshConnectors]);

  const renderContent = () => {
    if (bootstrapState.phase === 'bootstrapping') {
      return <SessionBootstrapScreen />;
    }

    if (bootstrapState.phase === 'unauthenticated') {
      return (
        <AuthScreen
          mode={authMode}
          loading={authPending}
          error={authError}
          onLogin={handleLogin}
          onSignUp={handleSignUp}
          onSwitchMode={() => {
            setAuthError(null);
            setAuthMode((current) => current === 'login' ? 'signup' : 'login');
          }}
        />
      );
    }

    if (bootstrapState.phase === 'connector-selection') {
      return <ConnectorSelectionScreen onSelectGarmin={() => {
        setGarminError(null);
        setGarminStep('credentials');
        setBootstrapState((current) => ({ ...current, phase: 'garmin-auth' }));
      }} />;
    }

    if (bootstrapState.phase === 'garmin-auth') {
      return (
        <GarminAuthScreen
          step={garminStep}
          loading={garminPending}
          error={garminError}
          onSubmitCredentials={handleGarminCredentials}
          onSubmitMfa={handleGarminMfa}
          onBack={() => {
            setGarminError(null);
            setGarminStep('credentials');
            setBootstrapState((current) => ({ ...current, phase: 'connector-selection' }));
          }}
        />
      );
    }

    if (bootstrapState.phase === 'syncing') {
      return (
        <InitialSyncScreen
          connectors={connectorsState.data}
          loading={connectorsState.loading}
          error={connectorsState.error}
          autoStart={syncAutoStart}
          onStartBackfill={startBackfill}
          onRetry={startBackfill}
          onCompleted={() => {
            setSyncAutoStart(false);
            setBootstrapState((current) => ({ ...current, phase: 'app' }));
          }}
        />
      );
    }

    return <AuthenticatedShell route={route} setRoute={setRoute} />;
  };

  return (
    <View style={styles.root}>
      <StatusBar style="light" />
      {renderContent()}
    </View>
  );
}

function AuthenticatedShell({ route, setRoute }) {
  const { width } = useWindowDimensions();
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
        return (
          <DashboardScreen
            onOpenWorkout={(workoutId) => setRoute({ name: 'workoutDetail', workoutId })}
            onOpenPlanning={() => setRoute({ name: 'planning' })}
            onOpenConnectors={() => setRoute({ name: 'connectors' })}
          />
        );
    }
  }, [route, setRoute]);

  return isWide ? (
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
  );
}

function determinePhase(currentUser, connectors) {
  if (!currentUser) {
    return 'unauthenticated';
  }

  const connector = connectors?.connectors?.[0] ?? null;
  if (!currentUser.hasAthleteProfile) {
    return connector?.authState === 'MfaRequired' ? 'garmin-auth' : 'connector-selection';
  }

  if (connector && !connector.lastSuccessfulSyncUtc) {
    return 'syncing';
  }

  return 'app';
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
  content: {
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
    width: 272,
    borderRightWidth: 1,
    borderRightColor: '#111827',
    backgroundColor: '#08111f',
    padding: 24,
    gap: 16,
  },
  railTitle: {
    color: '#ffffff',
    fontSize: 20,
    fontWeight: '800',
  },
  railSubtitle: {
    color: '#94a3b8',
    fontSize: 13,
    lineHeight: 18,
  },
  navStack: {
    gap: 10,
  },
  navButton: {
    borderRadius: 18,
    paddingHorizontal: 16,
    paddingVertical: 14,
    backgroundColor: '#0f172a',
    borderWidth: 1,
    borderColor: '#172033',
  },
  navButtonActive: {
    backgroundColor: '#14213d',
    borderColor: '#3b82f6',
  },
  navButtonCompact: {
    flex: 1,
    minWidth: 0,
    paddingHorizontal: 10,
    paddingVertical: 10,
    borderRadius: 14,
  },
  navPressed: {
    opacity: 0.82,
  },
  navLabel: {
    color: '#cbd5e1',
    fontSize: 14,
    fontWeight: '700',
  },
  navLabelActive: {
    color: '#ffffff',
  },
  navLabelCompact: {
    fontSize: 12,
    textAlign: 'center',
  },
  tabs: {
    flexDirection: 'row',
    gap: 8,
    paddingHorizontal: 12,
    paddingVertical: 12,
    borderTopWidth: 1,
    borderTopColor: '#111827',
    backgroundColor: '#08111f',
  },
});

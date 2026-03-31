import React, { useEffect, useMemo, useState } from 'react';
import { Text, View } from 'react-native';
import { ErrorState, Field, PrimaryButton, Screen, SectionCard, SecondaryRow, StatusPill, uiStyles } from '../shared/primitives';

export function ConnectorSelectionScreen({ onSelectGarmin }) {
  return (
    <Screen scroll={false}>
      <SectionCard eyebrow="CONNECTOR SETUP" title="Choose your data source">
        <View style={uiStyles.stack}>
          <Text style={uiStyles.body}>
            To start building your profile, analytics, and training plan, we need to import your training history first.
          </Text>
          <SecondaryRow label="Available now" value="Garmin" valueTone="accent" />
          <PrimaryButton label="Continue with Garmin" onPress={onSelectGarmin} />
        </View>
      </SectionCard>
    </Screen>
  );
}

export function GarminAuthScreen({
  step,
  loading,
  error,
  onSubmitCredentials,
  onSubmitMfa,
  onBack,
}) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [code, setCode] = useState('');

  const submit = async () => {
    if (step === 'mfa') {
      if (!code.trim()) return;
      await onSubmitMfa(code.trim());
      return;
    }

    if (!email.trim() || !password.trim()) return;
    await onSubmitCredentials(email.trim(), password);
  };

  return (
    <Screen scroll={false}>
      <SectionCard eyebrow="GARMIN" title={step === 'mfa' ? 'Confirm Garmin MFA' : 'Connect Garmin'}>
        <View style={uiStyles.stack}>
          <Text style={uiStyles.body}>
            {step === 'mfa'
              ? 'Garmin requested a verification code. Enter it here to finish the connection.'
              : 'Enter your Garmin credentials. After this, we will start the first historical import automatically.'}
          </Text>
          {step === 'mfa' ? (
            <Field label="Verification code" value={code} onChangeText={setCode} />
          ) : (
            <>
              <Field label="Garmin email" value={email} onChangeText={setEmail} />
              <Field label="Garmin password" value={password} onChangeText={setPassword} />
            </>
          )}
          {error ? <ErrorState title="Garmin connection failed" error={error} /> : null}
          <View style={uiStyles.actions}>
            <PrimaryButton label={loading ? 'Working...' : step === 'mfa' ? 'Verify and continue' : 'Connect Garmin'} onPress={submit} />
            <PrimaryButton tone="muted" label="Back" onPress={onBack} />
          </View>
        </View>
      </SectionCard>
    </Screen>
  );
}

export function InitialSyncScreen({
  connectors,
  loading,
  error,
  autoStart,
  onStartBackfill,
  onRetry,
  onCompleted,
}) {
  const [requestError, setRequestError] = useState(null);
  const [hasStarted, setHasStarted] = useState(false);

  const connector = connectors?.connectors?.[0] ?? null;
  const latestJob = connector?.currentSyncJob ?? null;
  const progress = useMemo(() => parseSyncProgress(latestJob?.cursor ?? latestJob?.lastError ?? '', latestJob), [latestJob]);
  const isRunning = connector?.status === 'Syncing' || latestJob?.status === 'Running' || loading;
  const isCompleted = Boolean(connector?.lastSuccessfulSyncUtc) && latestJob?.status !== 'Running';
  const isFailed = connector?.isPaused || latestJob?.status === 'Failed' || connector?.status === 'Failed';

  useEffect(() => {
    if (!autoStart) return;
    if (isCompleted || isRunning || hasStarted) return;

    let cancelled = false;
    setHasStarted(true);
    onStartBackfill().catch((err) => {
      if (!cancelled) {
        setRequestError(err);
        setHasStarted(false);
      }
    });

    return () => {
      cancelled = true;
    };
  }, [autoStart, hasStarted, isCompleted, isRunning, onStartBackfill]);

  useEffect(() => {
    if (isCompleted) {
      onCompleted();
    }
  }, [isCompleted, onCompleted]);

  const tone = useMemo(() => {
    if (isCompleted) return 'accent';
    if (isFailed) return 'warn';
    return 'default';
  }, [isCompleted, isFailed]);

  const visibleError = requestError || error;

  return (
    <Screen scroll={false}>
      <SectionCard
        eyebrow="INITIAL IMPORT"
        title="Importing your Garmin history"
        right={<StatusPill label={isCompleted ? 'Ready' : isFailed ? 'Needs attention' : 'Syncing'} tone={tone} />}
      >
        <View style={uiStyles.stack}>
          <Text style={uiStyles.body}>
            We are pulling your recent Garmin history into the app. This screen will unlock automatically once the first backfill is usable.
          </Text>
          <SecondaryRow label="Connector" value={connector ? `${connector.connector} · ${connector.status}` : 'Garmin · Starting'} />
          <SecondaryRow
            label="Latest sync"
            value={connector?.lastSuccessfulSyncUtc ? new Date(connector.lastSuccessfulSyncUtc).toLocaleString() : 'No successful sync yet'}
          />
          {latestJob ? (
            <>
              <SecondaryRow label="Current job" value={`${latestJob.syncType} · ${latestJob.status}`} />
              {progress ? <SecondaryRow label="Progress" value={progress.label} /> : null}
              <SecondaryRow label="Attempts" value={String(latestJob.attemptCount)} />
            </>
          ) : null}
          {visibleError ? <ErrorState title="Initial sync needs attention" error={visibleError} /> : null}
          <View style={uiStyles.actions}>
            {isFailed ? <PrimaryButton label="Retry backfill" onPress={async () => { setRequestError(null); setHasStarted(false); await onRetry(); }} /> : null}
            {!isRunning && !isCompleted && !isFailed ? <PrimaryButton label="Start backfill" onPress={async () => { setRequestError(null); setHasStarted(true); await onStartBackfill(); }} /> : null}
          </View>
        </View>
      </SectionCard>
    </Screen>
  );
}

function parseSyncProgress(cursor, latestJob) {
  if (!cursor || latestJob?.status !== 'Running') {
    return null;
  }

  const [domain, counts, identifier] = cursor.split(':');
  if (!domain || !counts?.includes('/')) {
    return { label: cursor };
  }

  const [completed, total] = counts.split('/');
  const completedNumber = Number.parseInt(completed, 10);
  const totalNumber = Number.parseInt(total, 10);
  if (!Number.isFinite(completedNumber) || !Number.isFinite(totalNumber)) {
    return { label: cursor };
  }

  const percent = totalNumber > 0 ? Math.max(0, Math.min(100, Math.round((completedNumber / totalNumber) * 100))) : 0;
  const title = domain === 'activities' ? 'Activities' : domain === 'wellness' ? 'Wellness' : domain;
  const suffix = identifier ? ` · ${identifier}` : '';
  return { label: `${title} ${completedNumber}/${totalNumber} (${percent}%)${suffix}` };
}

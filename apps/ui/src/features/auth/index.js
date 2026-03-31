import React, { useState } from 'react';
import { Text, View } from 'react-native';
import { ErrorState, Field, PrimaryButton, Screen, SectionCard, uiStyles } from '../shared/primitives';

export function AuthScreen({ mode, loading, error, onLogin, onSignUp, onSwitchMode }) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');

  const submit = async () => {
    if (!email.trim() || !password.trim()) {
      return;
    }

    if (mode === 'signup') {
      await onSignUp(email.trim(), password);
      return;
    }

    await onLogin(email.trim(), password);
  };

  return (
    <Screen scroll={false}>
      <SectionCard eyebrow="WELCOME" title={mode === 'signup' ? 'Create your account' : 'Sign in'}>
        <View style={uiStyles.stack}>
          <Text style={uiStyles.body}>
            {mode === 'signup'
              ? 'Create your account first, then we will connect Garmin and start your first import.'
              : 'Sign in to continue to connector setup and training data import.'}
          </Text>
          <Field label="Email" value={email} onChangeText={setEmail} />
          <Field label="Password" value={password} onChangeText={setPassword} />
          {error ? <ErrorState title="Authentication failed" error={error} /> : null}
          <PrimaryButton label={loading ? 'Working...' : mode === 'signup' ? 'Create account' : 'Sign in'} onPress={submit} />
          <PrimaryButton
            tone="muted"
            label={mode === 'signup' ? 'Already have an account? Sign in' : 'New here? Create account'}
            onPress={onSwitchMode}
          />
        </View>
      </SectionCard>
    </Screen>
  );
}

export function SessionBootstrapScreen() {
  return (
    <Screen scroll={false}>
      <SectionCard eyebrow="SESSION" title="Restoring your account">
        <Text style={uiStyles.body}>Checking your saved session and loading your current onboarding state.</Text>
      </SectionCard>
    </Screen>
  );
}

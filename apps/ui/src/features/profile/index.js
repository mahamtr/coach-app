import React, { useEffect, useState } from 'react';
import { profileApi } from '../../lib/api/profileApi';
import { ErrorState, Field, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';

export function ProfileScreen() {
  const { data, loading, error, reload } = useAsyncData(() => profileApi.getProfile(), []);
  const [form, setForm] = useState(null);

  useEffect(() => {
    if (data) {
      setForm({
        displayName: data.displayName,
        goal: data.goal,
        bio: data.bio,
        units: data.units,
      });
    }
  }, [data]);

  if (loading || !form) return <Screen><LoadingState label="Loading profile" /></Screen>;
  if (error) return <Screen><ErrorState title="Profile failed to load" error={error} onRetry={reload} /></Screen>;

  const save = async () => {
    await profileApi.updateProfile(form);
    reload();
  };

  return (
    <Screen>
      <SectionCard eyebrow="ATHLETE PROFILE" title={data.displayName}>
        <SecondaryRow label="Primary sport" value={data.primarySport} />
        <SecondaryRow label="Location" value={data.location} />
        <SecondaryRow label="Time zone" value={data.timeZone} />
        <SecondaryRow label="Garmin" value={data.garminConnected ? 'Connected' : 'Not connected'} />
      </SectionCard>

      <SectionCard eyebrow="SETTINGS" title="Edit profile">
        <Field label="Display name" value={form.displayName} onChangeText={(displayName) => setForm((current) => ({ ...current, displayName }))} />
        <Field label="Goal" value={form.goal} onChangeText={(goal) => setForm((current) => ({ ...current, goal }))} multiline />
        <Field label="Bio" value={form.bio} onChangeText={(bio) => setForm((current) => ({ ...current, bio }))} multiline />
        <Field label="Units" value={form.units} onChangeText={(units) => setForm((current) => ({ ...current, units }))} />
        <View style={uiStyles.actions}>
          <PrimaryButton label="Save profile" onPress={save} />
        </View>
      </SectionCard>
    </Screen>
  );
}

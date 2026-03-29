import React from 'react';
import { Text, View } from 'react-native';
import { LinkRow, Screen, SectionCard, uiStyles } from '../shared/primitives';

export function MoreScreen({ items, onNavigate }) {
  return (
    <Screen>
      <SectionCard eyebrow="MORE" title="More tools">
        <Text style={uiStyles.body}>
          Lower-frequency setup, analytics, and account areas stay here so the core mobile shell stays focused.
        </Text>
      </SectionCard>

      <SectionCard title="Explore">
        <View style={uiStyles.stack}>
          {items.map((item) => (
            <LinkRow
              key={item.key}
              title={item.label}
              subtitle={item.subtitle}
              onPress={() => onNavigate(item.key)}
            />
          ))}
        </View>
      </SectionCard>
    </Screen>
  );
}

import React from 'react';
import {
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  useWindowDimensions,
  View,
} from 'react-native';

// TODO: Couple these primitives to verified gluestack components incrementally.
export function Screen({ children, scroll = true }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  const content = <View style={[styles.screenContent, isNarrow && styles.screenContentNarrow]}>{children}</View>;
  if (!scroll) {
    return <View style={styles.screen}>{content}</View>;
  }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.screenScroll, isNarrow && styles.screenScrollNarrow]}>
      {content}
    </ScrollView>
  );
}

export function SectionCard({ title, eyebrow, children, right }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;

  return (
    <View style={[styles.card, isNarrow && styles.cardNarrow]}>
      {(title || eyebrow || right) && (
        <View style={[styles.cardHeader, isNarrow && styles.cardHeaderNarrow]}>
          <View style={styles.cardHeaderLeft}>
            {eyebrow ? <Text style={styles.eyebrow}>{eyebrow}</Text> : null}
            {title ? <Text style={[styles.cardTitle, isNarrow && styles.cardTitleNarrow]}>{title}</Text> : null}
          </View>
          {right}
        </View>
      )}
      {children}
    </View>
  );
}

export function MetricTile({ label, value, detail, onPress }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  const Comp = onPress ? Pressable : View;
  return (
    <Comp style={({ pressed }) => [styles.metricTile, isNarrow && styles.metricTileNarrow, onPress && pressed && styles.pressed]} onPress={onPress}>
      <Text style={styles.metricLabel}>{label}</Text>
      <Text style={[styles.metricValue, isNarrow && styles.metricValueNarrow]}>{value}</Text>
      <Text style={styles.metricDetail}>{detail}</Text>
    </Comp>
  );
}

export function PrimaryButton({ label, onPress, tone = 'accent' }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  return (
    <Pressable
      accessibilityRole="button"
      onPress={onPress}
      style={({ pressed }) => [
        styles.button,
        isNarrow && styles.buttonNarrow,
        tone === 'muted' ? styles.buttonMuted : styles.buttonAccent,
        pressed && styles.pressed,
      ]}
    >
      <Text style={tone === 'muted' ? styles.buttonTextMuted : styles.buttonTextAccent}>{label}</Text>
    </Pressable>
  );
}

export function SecondaryRow({ label, value, valueTone = 'default' }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  return (
    <View style={[styles.row, isNarrow && styles.rowNarrow]}>
      <Text style={styles.rowLabel}>{label}</Text>
      <Text style={[styles.rowValue, isNarrow && styles.rowValueNarrow, valueTone === 'accent' && styles.rowValueAccent]}>{value}</Text>
    </View>
  );
}

export function StatusPill({ label, tone = 'default' }) {
  return (
    <View style={[styles.pill, tone === 'accent' && styles.pillAccent, tone === 'warn' && styles.pillWarn]}>
      <Text style={styles.pillLabel}>{label}</Text>
    </View>
  );
}

export function EmptyState({ title, body }) {
  return (
    <SectionCard title={title}>
      <Text style={styles.body}>{body}</Text>
    </SectionCard>
  );
}

export function ErrorState({ title = 'Something failed', error, onRetry }) {
  return (
    <SectionCard eyebrow="ERROR" title={title}>
      <Text style={styles.body}>{String(error?.message || error)}</Text>
      {onRetry ? <PrimaryButton label="Retry" onPress={onRetry} /> : null}
    </SectionCard>
  );
}

export function LoadingState({ label = 'Loading...' }) {
  return (
    <SectionCard title={label}>
      <Text style={styles.body}>Fetching real seeded data from the API.</Text>
    </SectionCard>
  );
}

export function Field({ label, value, onChangeText, multiline = false }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  return (
    <View style={styles.fieldWrap}>
      <Text style={styles.fieldLabel}>{label}</Text>
      <TextInput
        accessibilityLabel={label}
        multiline={multiline}
        value={value}
        onChangeText={onChangeText}
        style={[styles.input, isNarrow && styles.inputNarrow, multiline && styles.inputMulti]}
        placeholderTextColor="#6b7280"
      />
    </View>
  );
}

export function LinkRow({ title, subtitle, onPress }) {
  const { width } = useWindowDimensions();
  const isNarrow = width < 480;
  return (
    <Pressable style={({ pressed }) => [styles.linkRow, isNarrow && styles.linkRowNarrow, pressed && styles.pressed]} onPress={onPress}>
      <View style={{ flex: 1 }}>
        <Text style={[styles.linkTitle, isNarrow && styles.linkTitleNarrow]}>{title}</Text>
        {subtitle ? <Text style={[styles.linkSubtitle, isNarrow && styles.linkSubtitleNarrow]}>{subtitle}</Text> : null}
      </View>
      <Text style={[styles.linkArrow, isNarrow && styles.linkArrowNarrow]}>›</Text>
    </Pressable>
  );
}

export const uiStyles = StyleSheet.create({
  splitGrid: {
    flexDirection: 'row',
    gap: 16,
    flexWrap: 'wrap',
  },
  splitItem: {
    flex: 1,
    minWidth: 260,
  },
  stack: {
    gap: 16,
  },
  actions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
  },
  body: {
    color: '#d4d4d8',
    fontSize: 14,
    lineHeight: 20,
  },
  heroTitle: {
    color: '#ffffff',
    fontSize: 30,
    fontWeight: '700',
  },
  heroMeta: {
    color: '#d4d4d8',
    fontSize: 14,
    lineHeight: 20,
  },
});

const styles = StyleSheet.create({
  screen: {
    flex: 1,
    backgroundColor: '#050816',
  },
  screenScroll: {
    padding: 20,
    paddingBottom: 120,
  },
  screenScrollNarrow: {
    padding: 12,
    paddingBottom: 108,
  },
  screenContent: {
    gap: 16,
    width: '100%',
    maxWidth: 1200,
    alignSelf: 'center',
  },
  screenContentNarrow: {
    gap: 12,
  },
  card: {
    backgroundColor: '#111827',
    borderRadius: 24,
    padding: 18,
    gap: 12,
    borderWidth: 1,
    borderColor: '#1f2937',
  },
  cardNarrow: {
    borderRadius: 18,
    padding: 14,
    gap: 10,
  },
  cardHeader: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    alignItems: 'flex-start',
  },
  cardHeaderNarrow: {
    flexDirection: 'column',
    alignItems: 'stretch',
  },
  cardHeaderLeft: {
    gap: 4,
    flex: 1,
  },
  eyebrow: {
    color: '#9ca3af',
    fontSize: 11,
    fontWeight: '700',
    letterSpacing: 0.8,
  },
  cardTitle: {
    color: '#fff',
    fontSize: 22,
    fontWeight: '700',
  },
  cardTitleNarrow: {
    fontSize: 18,
  },
  metricTile: {
    flex: 1,
    minWidth: 150,
    backgroundColor: '#0f172a',
    borderRadius: 22,
    padding: 18,
    gap: 8,
  },
  metricTileNarrow: {
    minWidth: '100%',
    borderRadius: 18,
    padding: 14,
    gap: 6,
  },
  metricLabel: {
    color: '#9ca3af',
    fontSize: 12,
    fontWeight: '600',
  },
  metricValue: {
    color: '#fff',
    fontSize: 28,
    fontWeight: '700',
  },
  metricValueNarrow: {
    fontSize: 24,
  },
  metricDetail: {
    color: '#34d399',
    fontSize: 12,
    fontWeight: '600',
  },
  button: {
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderRadius: 999,
  },
  buttonNarrow: {
    width: '100%',
    alignItems: 'center',
  },
  buttonAccent: {
    backgroundColor: '#10b981',
  },
  buttonMuted: {
    backgroundColor: '#1f2937',
  },
  buttonTextAccent: {
    color: '#04130d',
    fontWeight: '700',
  },
  buttonTextMuted: {
    color: '#fff',
    fontWeight: '700',
  },
  row: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    alignItems: 'center',
  },
  rowNarrow: {
    flexDirection: 'column',
    alignItems: 'flex-start',
  },
  rowLabel: {
    color: '#9ca3af',
    fontSize: 13,
  },
  rowValue: {
    color: '#fff',
    fontSize: 13,
    fontWeight: '600',
  },
  rowValueNarrow: {
    width: '100%',
  },
  rowValueAccent: {
    color: '#34d399',
  },
  pill: {
    borderRadius: 999,
    paddingHorizontal: 10,
    paddingVertical: 6,
    backgroundColor: '#1f2937',
    alignSelf: 'flex-start',
  },
  pillAccent: {
    backgroundColor: '#0f3c2f',
  },
  pillWarn: {
    backgroundColor: '#4a3419',
  },
  pillLabel: {
    color: '#fff',
    fontSize: 11,
    fontWeight: '700',
  },
  body: {
    color: '#d4d4d8',
    fontSize: 14,
    lineHeight: 20,
  },
  fieldWrap: {
    gap: 6,
  },
  fieldLabel: {
    color: '#9ca3af',
    fontSize: 12,
    fontWeight: '600',
  },
  input: {
    backgroundColor: '#0f172a',
    borderRadius: 16,
    color: '#fff',
    paddingHorizontal: 14,
    paddingVertical: 12,
    borderWidth: 1,
    borderColor: '#1f2937',
  },
  inputNarrow: {
    borderRadius: 14,
  },
  inputMulti: {
    minHeight: 88,
    textAlignVertical: 'top',
  },
  linkRow: {
    flexDirection: 'row',
    gap: 12,
    alignItems: 'center',
    backgroundColor: '#0f172a',
    borderRadius: 18,
    padding: 16,
  },
  linkRowNarrow: {
    alignItems: 'flex-start',
    padding: 14,
  },
  linkTitle: {
    color: '#fff',
    fontSize: 15,
    fontWeight: '600',
  },
  linkTitleNarrow: {
    fontSize: 14,
  },
  linkSubtitle: {
    color: '#9ca3af',
    fontSize: 12,
    marginTop: 4,
  },
  linkSubtitleNarrow: {
    lineHeight: 17,
  },
  linkArrow: {
    color: '#9ca3af',
    fontSize: 22,
  },
  linkArrowNarrow: {
    fontSize: 18,
    marginTop: 2,
  },
  pressed: {
    opacity: 0.85,
  },
});

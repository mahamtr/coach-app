import React, { useEffect, useMemo, useState } from 'react';
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import { goalsApi } from '../../lib/api/goalsApi';
import { ErrorState, Field, LinkRow, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';

const emptyGoalForm = {
  title: '',
  goalType: 'Race',
  status: 'Active',
  summary: '',
};

const emptyEventForm = {
  title: '',
  eventType: 'Race',
  eventDate: '2026-08-01',
  priority: 'A',
  location: '',
};

export function GoalsScreen() {
  const { width } = useWindowDimensions();
  const isMobile = width < 800;
  const { data, loading, error, reload } = useAsyncData(() => goalsApi.getGoalsEvents(), []);
  const [entityType, setEntityType] = useState('goal');
  const [selectedId, setSelectedId] = useState(null);
  const [goalForm, setGoalForm] = useState(emptyGoalForm);
  const [eventForm, setEventForm] = useState(emptyEventForm);
  const [editorOpen, setEditorOpen] = useState(false);

  const selectedGoal = useMemo(
    () => data?.goals?.find((goal) => String(goal.id) === selectedId) ?? null,
    [data, selectedId]
  );
  const selectedEvent = useMemo(
    () => data?.events?.find((eventItem) => String(eventItem.id) === selectedId) ?? null,
    [data, selectedId]
  );

  useEffect(() => {
    if (!data) {
      return;
    }

    if (!selectedId && data.goals.length) {
      loadGoal(data.goals[0], setSelectedId, setGoalForm, setEntityType, setEditorOpen, isMobile);
    }
  }, [data, selectedId, isMobile]);

  if (loading) return <Screen><LoadingState label="Loading goals and events" /></Screen>;
  if (error) return <Screen><ErrorState title="Goals and events failed to load" error={error} onRetry={reload} /></Screen>;

  const startNewGoal = () => {
    setEntityType('goal');
    setSelectedId('new-goal');
    setGoalForm(emptyGoalForm);
    if (isMobile) setEditorOpen(true);
  };

  const startNewEvent = () => {
    setEntityType('event');
    setSelectedId('new-event');
    setEventForm(emptyEventForm);
    if (isMobile) setEditorOpen(true);
  };

  const save = async () => {
    if (entityType === 'goal') {
      if (!goalForm.title.trim()) return;
      if (selectedId && selectedId !== 'new-goal') {
        await goalsApi.updateGoal(selectedId, goalForm);
      } else {
        await goalsApi.createGoal(goalForm);
      }
    } else {
      if (!eventForm.title.trim()) return;
      if (selectedId && selectedId !== 'new-event') {
        await goalsApi.updateEvent(selectedId, eventForm);
      } else {
        await goalsApi.createEvent(eventForm);
      }
    }

    resetSelection();
    reload();
  };

  const remove = async () => {
    if (!selectedId || selectedId === 'new-goal' || selectedId === 'new-event') {
      return;
    }

    if (entityType === 'goal') {
      await goalsApi.deleteGoal(selectedId);
    } else {
      await goalsApi.deleteEvent(selectedId);
    }

    resetSelection();
    reload();
  };

  const resetSelection = () => {
    setSelectedId(null);
    setGoalForm(emptyGoalForm);
    setEventForm(emptyEventForm);
    if (isMobile) {
      setEditorOpen(false);
    }
  };

  const editor = (
    <EditorCard
      entityType={entityType}
      selectedId={selectedId}
      goalForm={goalForm}
      eventForm={eventForm}
      setGoalForm={setGoalForm}
      setEventForm={setEventForm}
      onSave={save}
      onDelete={remove}
      onNewGoal={startNewGoal}
      onNewEvent={startNewEvent}
      onClose={resetSelection}
    />
  );

  return (
    <Screen>
      {isMobile ? (
        <>
          <SectionCard eyebrow="GOALS & EVENTS" title="Targets">
            <View style={styles.mobileHeaderActions}>
              <PrimaryButton label="Add goal" onPress={startNewGoal} />
              <PrimaryButton label="Add event" onPress={startNewEvent} tone="muted" />
            </View>
            <Segmented value={entityType} onChange={setEntityType} />
          </SectionCard>

          {entityType === 'goal' ? (
            <EntityList
              title="Goals"
              items={data.goals}
              type="goal"
              onSelect={(goal) => loadGoal(goal, setSelectedId, setGoalForm, setEntityType, setEditorOpen, true)}
            />
          ) : (
            <EntityList
              title="Events"
              items={data.events}
              type="event"
              onSelect={(eventItem) => loadEvent(eventItem, setSelectedId, setEventForm, setEntityType, setEditorOpen, true)}
            />
          )}

          {editorOpen ? editor : null}
        </>
      ) : (
        <View style={styles.desktopLayout}>
          <View style={styles.desktopLists}>
            <SectionCard eyebrow="GOALS" title="Goal stack" right={<PrimaryButton label="Add goal" onPress={startNewGoal} />}>
              <EntityList
                items={data.goals}
                type="goal"
                onSelect={(goal) => loadGoal(goal, setSelectedId, setGoalForm, setEntityType, setEditorOpen, false)}
              />
            </SectionCard>

            <SectionCard eyebrow="EVENTS" title="Race calendar" right={<PrimaryButton label="Add event" onPress={startNewEvent} tone="muted" />}>
              <EntityList
                items={data.events}
                type="event"
                onSelect={(eventItem) => loadEvent(eventItem, setSelectedId, setEventForm, setEntityType, setEditorOpen, false)}
              />
            </SectionCard>
          </View>

          <View style={styles.desktopEditor}>
            {editor}
          </View>
        </View>
      )}
    </Screen>
  );
}

function EntityList({ title, items, type, onSelect }) {
  return (
    <View style={uiStyles.stack}>
      {title ? <Text style={styles.listTitle}>{title}</Text> : null}
      {items.map((item) => (
        <LinkRow
          key={String(item.id)}
          title={type === 'goal' ? `${item.title} · ${item.goalType}` : `${item.title} · ${item.priority}`}
          subtitle={
            type === 'goal'
              ? `${item.status} · ${item.summary}`
              : `${item.eventDate} · ${item.location}`
          }
          onPress={() => onSelect(item)}
        />
      ))}
    </View>
  );
}

function EditorCard({
  entityType,
  selectedId,
  goalForm,
  eventForm,
  setGoalForm,
  setEventForm,
  onSave,
  onDelete,
  onNewGoal,
  onNewEvent,
  onClose,
}) {
  const isNew = selectedId === 'new-goal' || selectedId === 'new-event' || !selectedId;

  return (
    <SectionCard
      eyebrow="EDITOR"
      title={entityType === 'goal' ? 'Goal editor' : 'Event editor'}
      right={<Pressable onPress={onClose} style={({ pressed }) => [styles.closeChip, pressed && styles.pressed]}><Text style={styles.closeChipText}>Close</Text></Pressable>}
    >
      <Segmented value={entityType} onChange={(next) => (next === 'goal' ? onNewGoal() : onNewEvent())} />

      {entityType === 'goal' ? (
        <>
          <Field label="Title" value={goalForm.title} onChangeText={(title) => setGoalForm((current) => ({ ...current, title }))} />
          <Field label="Goal type" value={goalForm.goalType} onChangeText={(goalType) => setGoalForm((current) => ({ ...current, goalType }))} />
          <Field label="Status" value={goalForm.status} onChangeText={(status) => setGoalForm((current) => ({ ...current, status }))} />
          <Field label="Summary" value={goalForm.summary} onChangeText={(summary) => setGoalForm((current) => ({ ...current, summary }))} multiline />
        </>
      ) : (
        <>
          <Field label="Title" value={eventForm.title} onChangeText={(title) => setEventForm((current) => ({ ...current, title }))} />
          <Field label="Event type" value={eventForm.eventType} onChangeText={(eventType) => setEventForm((current) => ({ ...current, eventType }))} />
          <Field label="Event date" value={eventForm.eventDate} onChangeText={(eventDate) => setEventForm((current) => ({ ...current, eventDate }))} />
          <Field label="Priority" value={eventForm.priority} onChangeText={(priority) => setEventForm((current) => ({ ...current, priority }))} />
          <Field label="Location" value={eventForm.location} onChangeText={(location) => setEventForm((current) => ({ ...current, location }))} />
        </>
      )}

      <View style={uiStyles.actions}>
        <PrimaryButton label={isNew ? (entityType === 'goal' ? 'Add goal' : 'Add event') : 'Save'} onPress={onSave} />
        {!isNew ? <PrimaryButton label="Delete" tone="muted" onPress={onDelete} /> : null}
      </View>
    </SectionCard>
  );
}

function Segmented({ value, onChange }) {
  return (
    <View style={styles.segmented}>
      <SegmentOption label="Goals" active={value === 'goal'} onPress={() => onChange('goal')} />
      <SegmentOption label="Events" active={value === 'event'} onPress={() => onChange('event')} />
    </View>
  );
}

function SegmentOption({ label, active, onPress }) {
  return (
    <Pressable onPress={onPress} style={({ pressed }) => [styles.segmentOption, active && styles.segmentOptionActive, pressed && styles.pressed]}>
      <Text style={[styles.segmentLabel, active && styles.segmentLabelActive]}>{label}</Text>
    </Pressable>
  );
}

function loadGoal(goal, setSelectedId, setGoalForm, setEntityType, setEditorOpen, openEditor) {
  setEntityType('goal');
  setSelectedId(String(goal.id));
  setGoalForm({
    title: goal.title,
    goalType: goal.goalType,
    status: goal.status,
    summary: goal.summary,
  });
  if (openEditor) setEditorOpen(true);
}

function loadEvent(eventItem, setSelectedId, setEventForm, setEntityType, setEditorOpen, openEditor) {
  setEntityType('event');
  setSelectedId(String(eventItem.id));
  setEventForm({
    title: eventItem.title,
    eventType: eventItem.eventType,
    eventDate: eventItem.eventDate,
    priority: eventItem.priority,
    location: eventItem.location,
  });
  if (openEditor) setEditorOpen(true);
}

const styles = StyleSheet.create({
  desktopLayout: {
    flexDirection: 'row',
    gap: 16,
    alignItems: 'flex-start',
  },
  desktopLists: {
    flex: 1,
    gap: 16,
  },
  desktopEditor: {
    width: 420,
  },
  listTitle: {
    color: '#9ca3af',
    fontSize: 12,
    fontWeight: '700',
    letterSpacing: 0.4,
  },
  segmented: {
    flexDirection: 'row',
    gap: 8,
  },
  segmentOption: {
    flex: 1,
    paddingVertical: 12,
    borderRadius: 16,
    backgroundColor: '#0f172a',
    alignItems: 'center',
  },
  segmentOptionActive: {
    backgroundColor: '#10b981',
  },
  segmentLabel: {
    color: '#d1d5db',
    fontSize: 12,
    fontWeight: '700',
  },
  segmentLabelActive: {
    color: '#04130d',
  },
  mobileHeaderActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
    marginBottom: 12,
  },
  closeChip: {
    backgroundColor: '#0f172a',
    borderRadius: 999,
    paddingHorizontal: 10,
    paddingVertical: 8,
  },
  closeChipText: {
    color: '#d1d5db',
    fontSize: 11,
    fontWeight: '700',
  },
  pressed: {
    opacity: 0.85,
  },
});

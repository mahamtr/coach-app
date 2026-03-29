import React, { useEffect, useState } from 'react';
import { chatApi } from '../../lib/api/chatApi';
import { ErrorState, Field, LinkRow, LoadingState, PrimaryButton, Screen, SectionCard, SecondaryRow, uiStyles } from '../shared/primitives';
import { useAsyncData } from '../shared/useAsyncData';
import { View } from 'react-native';

export function ChatScreen() {
  const threadsState = useAsyncData(() => chatApi.getThreads(), []);
  const [selectedThreadId, setSelectedThreadId] = useState(null);
  const [message, setMessage] = useState('Should I reduce Thursday intensity?');
  const threadState = useAsyncData(
    () => (selectedThreadId ? chatApi.getThread(selectedThreadId) : Promise.resolve(null)),
    [selectedThreadId]
  );

  useEffect(() => {
    if (!selectedThreadId && threadsState.data?.length) {
      setSelectedThreadId(String(threadsState.data[0].id));
    }
  }, [selectedThreadId, threadsState.data]);

  if (threadsState.loading) return <Screen><LoadingState label="Loading chat" /></Screen>;
  if (threadsState.error) return <Screen><ErrorState title="Chat failed to load" error={threadsState.error} onRetry={threadsState.reload} /></Screen>;

  const sendMessage = async () => {
    if (!selectedThreadId || !message.trim()) return;
    await chatApi.sendMessage(selectedThreadId, message.trim());
    setMessage('');
    threadState.reload();
    threadsState.reload();
  };

  return (
    <Screen>
      <SectionCard eyebrow="CHAT" title="Structured analytics conversation">
        <View style={uiStyles.splitGrid}>
          <View style={uiStyles.splitItem}>
            {threadsState.data.map((thread) => (
              <LinkRow
                key={String(thread.id)}
                title={thread.title}
                subtitle={new Date(thread.updatedUtc).toLocaleString()}
                onPress={() => setSelectedThreadId(String(thread.id))}
              />
            ))}
          </View>
          <View style={uiStyles.splitItem}>
            {threadState.loading ? <LoadingState label="Loading thread" /> : null}
            {threadState.error ? <ErrorState title="Thread failed to load" error={threadState.error} onRetry={threadState.reload} /> : null}
            {threadState.data ? (
              <SectionCard title={threadState.data.title}>
                {threadState.data.messages.map((entry) => (
                  <SecondaryRow
                    key={String(entry.id)}
                    label={entry.role.toUpperCase()}
                    value={entry.content}
                  />
                ))}
                <Field label="Ask the data" value={message} onChangeText={setMessage} multiline />
                <PrimaryButton label="Send message" onPress={sendMessage} />
              </SectionCard>
            ) : null}
          </View>
        </View>
      </SectionCard>
    </Screen>
  );
}

import { apiClient } from './apiClient';

export const chatApi = {
  getThreads() {
    return apiClient.get('/api/chat/threads');
  },
  getThread(id) {
    return apiClient.get(`/api/chat/threads/${id}`);
  },
  sendMessage(id, content) {
    return apiClient.post(`/api/chat/threads/${id}/messages`, { content });
  },
};

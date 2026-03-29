import { apiClient } from './apiClient';

export const connectorsApi = {
  getConnectors() {
    return apiClient.get('/api/connectors');
  },
  sync() {
    return apiClient.post('/api/connectors/sync', {});
  },
  retryPublishing(id) {
    return apiClient.post(`/api/connectors/publishing/${id}/retry`, {});
  },
};

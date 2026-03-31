import { apiClient } from './apiClient';

export const connectorsApi = {
  getConnectors() {
    return apiClient.get('/api/connectors');
  },
  loginGarmin(email, password, isChinaAccount = false) {
    return apiClient.post('/api/connectors/garmin/login', { email, password, isChinaAccount });
  },
  completeGarminMfa(code) {
    return apiClient.post('/api/connectors/garmin/mfa', { code });
  },
  backfill() {
    return apiClient.post('/api/connectors/garmin/backfill', {});
  },
  sync() {
    return apiClient.post('/api/connectors/sync', {});
  },
  retryPublishing(id) {
    return apiClient.post(`/api/connectors/publishing/${id}/retry`, {});
  },
};

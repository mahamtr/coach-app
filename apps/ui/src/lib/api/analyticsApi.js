import { apiClient } from './apiClient';

export const analyticsApi = {
  getSnapshots() {
    return apiClient.get('/api/analytics/snapshots');
  },
  getSummary() {
    return apiClient.get('/api/analytics/summary');
  },
};

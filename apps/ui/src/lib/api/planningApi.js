import { apiClient } from './apiClient';

export const planningApi = {
  getWeek() {
    return apiClient.get('/api/planning/week');
  },
  regenerateWeek() {
    return apiClient.post('/api/planning/week/regenerate', {});
  },
  approveWeek() {
    return apiClient.post('/api/planning/week/approve', {});
  },
  adjustLoad(targetLoad) {
    return apiClient.post('/api/planning/week/adjust-load', { targetLoad });
  },
};

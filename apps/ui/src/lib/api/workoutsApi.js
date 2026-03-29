import { apiClient } from './apiClient';

export const workoutsApi = {
  getWorkout(id) {
    return apiClient.get(`/api/workouts/${id}`);
  },
  moveWorkout(id, targetDate) {
    return apiClient.put(`/api/workouts/${id}/move`, { targetDate });
  },
  publishWorkout(id) {
    return apiClient.post(`/api/workouts/${id}/publish`, {});
  },
};

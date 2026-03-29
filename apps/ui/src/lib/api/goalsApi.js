import { apiClient } from './apiClient';

export const goalsApi = {
  getGoalsEvents() {
    return apiClient.get('/api/goals-events');
  },
  createGoal(payload) {
    return apiClient.post('/api/goals-events/goals', payload);
  },
  updateGoal(goalId, payload) {
    return apiClient.put(`/api/goals-events/goals/${goalId}`, payload);
  },
  deleteGoal(goalId) {
    return apiClient.delete(`/api/goals-events/goals/${goalId}`);
  },
  createEvent(payload) {
    return apiClient.post('/api/goals-events/events', payload);
  },
  updateEvent(eventId, payload) {
    return apiClient.put(`/api/goals-events/events/${eventId}`, payload);
  },
  deleteEvent(eventId) {
    return apiClient.delete(`/api/goals-events/events/${eventId}`);
  },
};

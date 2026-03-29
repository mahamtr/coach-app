import { apiClient } from './apiClient';

export const calendarApi = {
  getWeek(weekStart) {
    return apiClient.get(`/api/calendar${weekStart ? `?weekStart=${weekStart}` : ''}`);
  },
  getMonth(monthStart) {
    return apiClient.get(`/api/calendar/month${monthStart ? `?monthStart=${monthStart}` : ''}`);
  },
};

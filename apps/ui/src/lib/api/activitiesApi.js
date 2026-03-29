import { apiClient } from './apiClient';

export const activitiesApi = {
  getActivity(id) {
    return apiClient.get(`/api/activities/${id}`);
  },
};

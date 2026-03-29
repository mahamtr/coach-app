import { apiClient } from './apiClient';

export const profileApi = {
  getProfile() {
    return apiClient.get('/api/profile');
  },
  updateProfile(payload) {
    return apiClient.put('/api/profile', payload);
  },
};

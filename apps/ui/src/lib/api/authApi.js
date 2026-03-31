import { apiClient } from './apiClient';

export const authApi = {
  signUp(email, password) {
    return apiClient.post('/api/auth/signup', { email, password });
  },
  login(email, password) {
    return apiClient.post('/api/auth/login', { email, password });
  },
  me() {
    return apiClient.get('/api/auth/me');
  },
};

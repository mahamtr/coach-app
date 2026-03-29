import { apiClient } from './apiClient';

export const availabilityApi = {
  getAvailability() {
    return apiClient.get('/api/availability');
  },
  updateBlock(blockId, availableMinutes, windowLabel) {
    return apiClient.put('/api/availability', {
      blockId,
      availableMinutes,
      windowLabel,
    });
  },
};

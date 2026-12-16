import { axiosClient } from '@/api/axiosClient';

export interface WebPushConfigResponse {
  enabled: boolean;
  publicKey: string | null;
}

export interface UpsertPushSubscriptionRequest {
  endpoint: string;
  p256dh: string;
  auth: string;
}

export const pushApi = {
  getConfig: async (): Promise<WebPushConfigResponse> => {
    const { data } = await axiosClient.get<WebPushConfigResponse>('/api/push-subscriptions/config');
    return data;
  },

  subscribe: async (payload: UpsertPushSubscriptionRequest): Promise<void> => {
    await axiosClient.post('/api/push-subscriptions', payload);
  },

  unsubscribe: async (endpoint: string): Promise<void> => {
    await axiosClient.post('/api/push-subscriptions/unsubscribe', { endpoint });
  },
};

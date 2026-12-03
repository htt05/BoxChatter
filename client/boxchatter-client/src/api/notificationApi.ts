import { axiosClient } from '@/api/axiosClient';
import type {
  NotificationPagedResponse,
  NotificationUnreadCountResponse,
} from '@/types/notification';

export const notificationApi = {
  async getNotifications(params?: {
    cursor?: string | null;
    limit?: number;
    unreadOnly?: boolean;
  }): Promise<NotificationPagedResponse> {
    const { data } = await axiosClient.get<NotificationPagedResponse>('/api/notifications', {
      params: {
        cursor: params?.cursor ?? undefined,
        limit: params?.limit ?? 20,
        unreadOnly: params?.unreadOnly ?? false,
      },
    });
    return data;
  },

  async getUnreadCount(): Promise<NotificationUnreadCountResponse> {
    const { data } = await axiosClient.get<NotificationUnreadCountResponse>(
      '/api/notifications/unread-count',
    );
    return data;
  },

  async markAsRead(notificationId: string): Promise<NotificationUnreadCountResponse> {
    const { data } = await axiosClient.put<NotificationUnreadCountResponse>(
      `/api/notifications/${notificationId}/read`,
    );
    return data;
  },

  async markAllAsRead(): Promise<NotificationUnreadCountResponse> {
    const { data } = await axiosClient.put<NotificationUnreadCountResponse>(
      '/api/notifications/read-all',
    );
    return data;
  },
};

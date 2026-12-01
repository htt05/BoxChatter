import { axiosClient } from '@/api/axiosClient';
import type {
  BlockedUserItem,
  FriendItem,
  FriendRequestItem,
  FriendRequestType,
  FriendSuggestionItem,
} from '@/types/friend';

export const friendApi = {
  async getFriends(query?: string): Promise<FriendItem[]> {
    const { data } = await axiosClient.get<FriendItem[]>('/api/friends', {
      params: query ? { q: query } : undefined,
    });
    return data;
  },

  async getSuggestions(limit = 12): Promise<FriendSuggestionItem[]> {
    const { data } = await axiosClient.get<FriendSuggestionItem[]>('/api/friends/suggestions', {
      params: { limit },
    });
    return data;
  },

  async getRequests(type: FriendRequestType): Promise<FriendRequestItem[]> {
    const { data } = await axiosClient.get<FriendRequestItem[]>('/api/friends/requests', {
      params: { type },
    });
    return data;
  },

  async getBlockedUsers(): Promise<BlockedUserItem[]> {
    const { data } = await axiosClient.get<BlockedUserItem[]>('/api/friends/blocked');
    return data;
  },

  async sendRequest(targetId: string): Promise<FriendRequestItem> {
    const { data } = await axiosClient.post<FriendRequestItem>(`/api/friends/request/${targetId}`);
    return data;
  },

  async cancelRequest(targetId: string): Promise<void> {
    await axiosClient.delete(`/api/friends/request/${targetId}`);
  },

  async acceptRequest(requestId: string): Promise<void> {
    await axiosClient.put(`/api/friends/accept/${requestId}`);
  },

  async declineRequest(requestId: string): Promise<void> {
    await axiosClient.put(`/api/friends/decline/${requestId}`);
  },

  async unfriend(friendId: string): Promise<void> {
    await axiosClient.delete(`/api/friends/${friendId}`);
  },

  async blockUser(targetId: string): Promise<void> {
    await axiosClient.post(`/api/friends/block/${targetId}`);
  },

  async unblockUser(targetId: string): Promise<void> {
    await axiosClient.delete(`/api/friends/block/${targetId}`);
  },
};

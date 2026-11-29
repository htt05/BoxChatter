import { axiosClient } from '@/api/axiosClient';
import type { FriendItem } from '@/types/friend';
import type { UpdateProfileRequest, UserProfile, UserSearchItem } from '@/types/user';

export const userApi = {
  async getProfile(userId: string): Promise<UserProfile> {
    const { data } = await axiosClient.get<UserProfile>(`/api/users/${userId}`);
    return data;
  },

  async getUserFriends(userId: string): Promise<FriendItem[]> {
    const { data } = await axiosClient.get<FriendItem[]>(`/api/users/${userId}/friends`);
    return data;
  },

  async updateProfile(payload: UpdateProfileRequest): Promise<UserProfile> {
    const { data } = await axiosClient.put<UserProfile>('/api/users/profile', payload);
    return data;
  },

  async searchUsers(query: string, limit = 20): Promise<UserSearchItem[]> {
    const { data } = await axiosClient.get<UserSearchItem[]>('/api/users/search', {
      params: { q: query, limit },
    });
    return data;
  },
};

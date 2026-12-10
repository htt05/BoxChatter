import { axiosClient } from '@/api/axiosClient';
import type {
  AiBotProfile,
  ConversationItem,
  CreateGroupConversationRequest,
  MessageItem,
  SendMessageRequest,
  UpdateGroupConversationRequest,
} from '@/types/chat';
import type { CursorPagedResponse } from '@/types/post';

export const chatApi = {
  async getConversations(): Promise<ConversationItem[]> {
    const { data } = await axiosClient.get<ConversationItem[]>('/api/conversations');
    return data;
  },

  async getConversationById(conversationId: string): Promise<ConversationItem> {
    const { data } = await axiosClient.get<ConversationItem>(`/api/conversations/${conversationId}`);
    return data;
  },

  async getOrCreateDirect(targetUserId: string): Promise<ConversationItem> {
    const { data } = await axiosClient.post<ConversationItem>(
      `/api/conversations/direct/${targetUserId}`,
    );
    return data;
  },

  async getAiBotProfile(): Promise<AiBotProfile | null> {
    try {
      const { data } = await axiosClient.get<AiBotProfile>('/api/conversations/ai-bot');
      return data;
    } catch {
      return null;
    }
  },

  async getOrCreateAiBotConversation(): Promise<ConversationItem> {
    const { data } = await axiosClient.post<ConversationItem>('/api/conversations/ai-bot');
    return data;
  },

  async createGroup(payload: CreateGroupConversationRequest): Promise<ConversationItem> {
    const { data } = await axiosClient.post<ConversationItem>('/api/conversations/group', payload);
    return data;
  },

  async updateGroup(
    conversationId: string,
    payload: UpdateGroupConversationRequest,
  ): Promise<ConversationItem> {
    const { data } = await axiosClient.put<ConversationItem>(
      `/api/conversations/${conversationId}`,
      payload,
    );
    return data;
  },

  async updateTheme(conversationId: string, themeColor: string): Promise<ConversationItem> {
    const { data } = await axiosClient.put<ConversationItem>(
      `/api/conversations/${conversationId}/theme`,
      { themeColor },
    );
    return data;
  },

  async addParticipants(conversationId: string, userIds: string[]): Promise<ConversationItem> {
    const { data } = await axiosClient.post<ConversationItem>(
      `/api/conversations/${conversationId}/participants`,
      { userIds },
    );
    return data;
  },

  async removeParticipant(conversationId: string, userId: string): Promise<void> {
    await axiosClient.delete(`/api/conversations/${conversationId}/participants/${userId}`);
  },

  async getMessages(
    conversationId: string,
    cursor?: string | null,
    limit = 25,
  ): Promise<CursorPagedResponse<MessageItem>> {
    const { data } = await axiosClient.get<CursorPagedResponse<MessageItem>>(
      `/api/conversations/${conversationId}/messages`,
      {
        params: {
          ...(cursor ? { cursor } : {}),
          limit,
        },
      },
    );
    return data;
  },

  async sendMessage(
    conversationId: string,
    payload: SendMessageRequest,
  ): Promise<MessageItem> {
    const { data } = await axiosClient.post<MessageItem>(
      `/api/conversations/${conversationId}/messages`,
      payload,
    );
    return data;
  },

  async markAsRead(conversationId: string, messageId: string): Promise<void> {
    await axiosClient.put(`/api/conversations/${conversationId}/read`, { messageId });
  },

  async deleteMessage(messageId: string): Promise<void> {
    await axiosClient.delete(`/api/messages/${messageId}`);
  },
};

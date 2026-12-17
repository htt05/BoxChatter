import { useEffect } from 'react';
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { chatApi } from '@/api/chatApi';
import { dismissConversationNotice } from '@/features/notifications/hooks/useMessageNotifier';
import {
  appendMessageToCache,
  invokeJoinConversation,
  invokeMarkAsRead,
  upsertConversationInCache,
} from '@/hooks/useSignalR';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';
import type {
  ConversationItem,
  CreateGroupConversationRequest,
  SendMessageRequest,
  UpdateGroupConversationRequest,
} from '@/types/chat';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export const chatQueryKeys = {
  conversations: ['conversations'] as const,
  messages: (conversationId: string) => ['messages', conversationId] as const,
  aiBot: ['aiBot'] as const,
};

const inFlightDirectChats = new Map<string, Promise<ConversationItem>>();
let inFlightAiBotChat: Promise<ConversationItem> | null = null;

function findCachedDirectConversation(
  conversations: ConversationItem[] | undefined,
  targetUserId: string,
): ConversationItem | undefined {
  return conversations?.find(
    (conv) =>
      conv.type === 'Direct' &&
      conv.participants.some((participant) => participant.userId === targetUserId),
  );
}

function findCachedAiBotConversation(
  conversations: ConversationItem[] | undefined,
): ConversationItem | undefined {
  return conversations?.find(
    (conv) =>
      conv.type === 'Direct' &&
      (Boolean(conv.isBot) || conv.participants.some((participant) => Boolean(participant.isBot))),
  );
}

export function useAiBotProfile() {
  const userId = useAuthStore((state) => state.user?.id);

  return useQuery({
    queryKey: chatQueryKeys.aiBot,
    queryFn: () => chatApi.getAiBotProfile(),
    enabled: Boolean(userId),
    staleTime: 10 * 60 * 1000,
  });
}

export function useOpenAiBotChat() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => {
      const cached = findCachedAiBotConversation(
        queryClient.getQueryData<ConversationItem[]>(chatQueryKeys.conversations),
      );
      if (cached) {
        return Promise.resolve(cached);
      }

      if (!inFlightAiBotChat) {
        inFlightAiBotChat = chatApi.getOrCreateAiBotConversation().finally(() => {
          inFlightAiBotChat = null;
        });
      }

      return inFlightAiBotChat;
    },
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      void invokeJoinConversation(conversation.id);
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể mở BoxChatter AI',
        message: extractApiErrorMessage(error, 'Trợ lý AI hiện đang tạm ngưng hoạt động.'),
        color: 'red',
      });
    },
  });
}

export function useConversations() {
  const userId = useAuthStore((state) => state.user?.id);
  const syncOnlineUsers = useChatStore((state) => state.syncOnlineUsers);

  const query = useQuery({
    queryKey: chatQueryKeys.conversations,
    queryFn: () => chatApi.getConversations(),
    enabled: Boolean(userId),
  });

  useEffect(() => {
    if (!query.data) {
      return;
    }

    const knownIds = Array.from(
      new Set(query.data.flatMap((conv) => conv.participants.map((p) => p.userId))),
    );
    const onlineIds = Array.from(
      new Set(
        query.data
          .flatMap((conv) => conv.participants)
          .filter((p) => p.isOnline)
          .map((p) => p.userId),
      ),
    );
    syncOnlineUsers(onlineIds, knownIds);
  }, [query.data, syncOnlineUsers]);

  return query;
}

export function useMessages(conversationId: string | null) {
  const isSignalRConnected = useChatStore((state) => state.isSignalRConnected);

  return useInfiniteQuery({
    queryKey: chatQueryKeys.messages(conversationId ?? ''),
    queryFn: ({ pageParam }) => chatApi.getMessages(conversationId!, pageParam, 25),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (lastPage) => (lastPage.hasMore ? (lastPage.nextCursor ?? undefined) : undefined),
    enabled: Boolean(conversationId),
    refetchOnMount: 'always',
    refetchInterval: isSignalRConnected ? false : 4000,
  });
}

export function useOpenDirectChat() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (targetUserId: string) => {
      const cached = findCachedDirectConversation(
        queryClient.getQueryData<ConversationItem[]>(chatQueryKeys.conversations),
        targetUserId,
      );
      if (cached) {
        return Promise.resolve(cached);
      }

      const existingRequest = inFlightDirectChats.get(targetUserId);
      if (existingRequest) {
        return existingRequest;
      }

      const request = chatApi.getOrCreateDirect(targetUserId).finally(() => {
        inFlightDirectChats.delete(targetUserId);
      });
      inFlightDirectChats.set(targetUserId, request);
      return request;
    },
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      void invokeJoinConversation(conversation.id);
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể mở cuộc trò chuyện',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi tạo cuộc trò chuyện.'),
        color: 'red',
      });
    },
  });
}

export function useSendMessage(conversationId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: SendMessageRequest) => chatApi.sendMessage(conversationId, payload),
    onSuccess: (message) => {
      appendMessageToCache(queryClient, message);
      queryClient.setQueryData<ConversationItem[]>(chatQueryKeys.conversations, (old) => {
        if (!old) {
          return old;
        }
        const updated = old.map((conv) =>
          conv.id === conversationId
            ? {
                ...conv,
                updatedAt: message.createdAt,
                unreadCount: 0,
                lastMessage: {
                  id: message.id,
                  senderId: message.sender.id,
                  senderName: message.sender.fullName,
                  content: message.content,
                  messageType: message.messageType,
                  isDeleted: message.isDeleted,
                  createdAt: message.createdAt,
                },
              }
            : conv,
        );
        return [...updated].sort(
          (a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime(),
        );
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Gửi tin nhắn thất bại',
        message: extractApiErrorMessage(error, 'Không thể gửi tin nhắn này.'),
        color: 'red',
      });
      void queryClient.invalidateQueries({ queryKey: chatQueryKeys.conversations });
      void queryClient.invalidateQueries({ queryKey: ['conversation', conversationId] });
    },
  });
}

export function useDeleteMessage(conversationId: string) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (messageId: string) => chatApi.deleteMessage(messageId),
    onSuccess: (_data, messageId) => {
      queryClient.setQueryData<ConversationItem[]>(chatQueryKeys.conversations, (old) =>
        old?.map((conv) =>
          conv.id === conversationId && conv.lastMessage?.id === messageId
            ? {
                ...conv,
                lastMessage: {
                  ...conv.lastMessage,
                  isDeleted: true,
                  content: null,
                },
              }
            : conv,
        ),
      );
    },
    onError: (error) => {
      notifications.show({
        title: 'Thu hồi thất bại',
        message: extractApiErrorMessage(error, 'Không thể thu hồi tin nhắn.'),
        color: 'red',
      });
    },
  });
}

export function useMarkAsRead() {
  const queryClient = useQueryClient();
  const currentUserId = useAuthStore((state) => state.user?.id);

  return useMutation({
    mutationFn: async ({
      conversationId,
      messageId,
    }: {
      conversationId: string;
      messageId: string;
    }) => {
      const sentViaHub = await invokeMarkAsRead(conversationId, messageId);
      if (!sentViaHub) {
        await chatApi.markAsRead(conversationId, messageId);
      }
    },
    onSuccess: (_data, { conversationId, messageId }) => {
      dismissConversationNotice(conversationId);
      const now = new Date().toISOString();
      queryClient.setQueryData<ConversationItem[]>(chatQueryKeys.conversations, (old) =>
        old?.map((conv) => {
          if (conv.id !== conversationId) {
            return conv;
          }
          return {
            ...conv,
            unreadCount: 0,
            participants: conv.participants.map((p) =>
              p.userId === currentUserId
                ? { ...p, lastReadMessageId: messageId, lastReadAt: now }
                : p,
            ),
          };
        }),
      );
    },
  });
}

export function useCreateGroup() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateGroupConversationRequest) => chatApi.createGroup(payload),
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      void invokeJoinConversation(conversation.id);
      notifications.show({
        title: 'Đã tạo nhóm chat',
        message: `Nhóm "${conversation.displayName}" đã sẵn sàng.`,
        color: 'green',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể tạo nhóm',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi tạo nhóm chat.'),
        color: 'red',
      });
    },
  });
}

export function useUpdateGroup() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      conversationId,
      payload,
    }: {
      conversationId: string;
      payload: UpdateGroupConversationRequest;
    }) => chatApi.updateGroup(conversationId, payload),
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      notifications.show({
        title: 'Đã cập nhật nhóm',
        message: 'Thông tin nhóm đã được lưu.',
        color: 'blue',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Cập nhật thất bại',
        message: extractApiErrorMessage(error, 'Không thể cập nhật thông tin nhóm.'),
        color: 'red',
      });
    },
  });
}

export function useAddParticipants() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      conversationId,
      userIds,
    }: {
      conversationId: string;
      userIds: string[];
    }) => chatApi.addParticipants(conversationId, userIds),
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      notifications.show({
        title: 'Đã thêm thành viên',
        message: 'Thành viên mới đã được thêm vào nhóm.',
        color: 'green',
      });
    },
    onError: (error) => {
      notifications.show({
        title: 'Không thể thêm thành viên',
        message: extractApiErrorMessage(error, 'Đã xảy ra lỗi khi thêm thành viên.'),
        color: 'red',
      });
    },
  });
}

export function useRemoveParticipant() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      conversationId,
      userId,
    }: {
      conversationId: string;
      userId: string;
    }) => chatApi.removeParticipant(conversationId, userId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: chatQueryKeys.conversations });
    },
    onError: (error) => {
      notifications.show({
        title: 'Thao tác thất bại',
        message: extractApiErrorMessage(error, 'Không thể xóa hoặc rời khỏi nhóm.'),
        color: 'red',
      });
    },
  });
}

export function useUpdateConversationTheme() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      conversationId,
      themeColor,
    }: {
      conversationId: string;
      themeColor: string;
    }) => chatApi.updateTheme(conversationId, themeColor),
    onMutate: async ({ conversationId, themeColor }) => {
      await queryClient.cancelQueries({ queryKey: chatQueryKeys.conversations });
      const prevConversations = queryClient.getQueryData<ConversationItem[]>(
        chatQueryKeys.conversations,
      );
      const prevSingle = queryClient.getQueryData<ConversationItem>([
        'conversation',
        conversationId,
      ]);

      queryClient.setQueryData<ConversationItem[]>(chatQueryKeys.conversations, (old) =>
        old?.map((conv) => (conv.id === conversationId ? { ...conv, themeColor } : conv)),
      );
      queryClient.setQueryData<ConversationItem>(['conversation', conversationId], (old) =>
        old ? { ...old, themeColor } : old,
      );

      return { prevConversations, prevSingle, conversationId };
    },
    onSuccess: (conversation) => {
      upsertConversationInCache(queryClient, conversation);
      queryClient.setQueryData<ConversationItem>(
        ['conversation', conversation.id],
        conversation,
      );
    },
    onError: (error, _vars, context) => {
      if (context?.prevConversations) {
        queryClient.setQueryData(chatQueryKeys.conversations, context.prevConversations);
      }
      if (context?.prevSingle) {
        queryClient.setQueryData(
          ['conversation', context.conversationId],
          context.prevSingle,
        );
      }
      notifications.show({
        title: 'Đổi màu thất bại',
        message: extractApiErrorMessage(error, 'Không thể cập nhật màu đoạn chat.'),
        color: 'red',
      });
    },
  });
}
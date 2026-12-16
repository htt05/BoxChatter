import { createElement, useEffect, useRef } from 'react';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { notifications as mantineNotifications } from '@mantine/notifications';
import { type InfiniteData, type QueryClient, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';
import { authApi } from '@/api/authApi';
import { notificationApi } from '@/api/notificationApi';
import { friendQueryKeys } from '@/features/friends/hooks/useFriends';
import { NotificationToastContent } from '@/features/notifications/components/NotificationToastContent';
import {
  applyOptimisticMarkAsRead,
  notificationQueryKeys,
  prependNotificationToCaches,
  removeNotificationsFromCaches,
  rollbackOptimisticMarkAsRead,
} from '@/features/notifications/hooks/useNotifications';
import { getNotificationTargetUrl } from '@/features/notifications/utils/notificationHelpers';
import {
  dismissConversationNotice,
  getViewportFlags,
  notifyIncomingMessage,
} from '@/features/notifications/hooks/useMessageNotifier';
import { isConversationActivelyViewed } from '@/features/notifications/utils/messageNotificationHelpers';
import { userQueryKeys } from '@/features/profile/hooks/useProfile';
import { extractApiErrorMessage } from '@/utils/errorMessage';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { ConversationItem, MessageItem } from '@/types/chat';
import type { FriendItem } from '@/types/friend';
import type { NotificationItem, NotificationPagedResponse } from '@/types/notification';
import type { CursorPagedResponse } from '@/types/post';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5000';

function isJwtExpiringSoon(token: string, bufferSeconds = 30): boolean {
  try {
    const parts = token.split('.');
    if (parts.length !== 3) {
      return true;
    }
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4);
    const payload = JSON.parse(window.atob(padded)) as { exp?: number };
    if (typeof payload.exp !== 'number') {
      return false;
    }
    return payload.exp * 1000 <= Date.now() + bufferSeconds * 1000;
  } catch {
    return false;
  }
}

async function resolveSignalRAccessToken(): Promise<string> {
  const currentToken = useAuthStore.getState().accessToken;
  if (currentToken && !isJwtExpiringSoon(currentToken)) {
    return currentToken;
  }

  try {
    const refreshed = await authApi.refreshToken();
    useAuthStore.getState().setAuth(refreshed.accessToken, refreshed.user, refreshed.refreshToken);
    return refreshed.accessToken;
  } catch {
    return currentToken ?? '';
  }
}

let sharedConnection: HubConnection | null = null;

export function getSignalRConnection(): HubConnection | null {
  return sharedConnection;
}

export async function stopSignalR(): Promise<void> {
  const conn = sharedConnection;
  sharedConnection = null;
  useChatStore.getState().setSignalRConnected(false);
  if (conn) {
    try {
      await conn.stop();
    } catch {
      // Ignore errors while tearing down connection on logout
    }
  }
}

export async function invokeJoinConversation(conversationId: string): Promise<void> {
  if (sharedConnection?.state === HubConnectionState.Connected) {
    try {
      await sharedConnection.invoke('JoinConversation', conversationId);
    } catch {
      // Ignore transient hub invocation errors
    }
  }
}

export async function invokeSendTyping(conversationId: string, isTyping: boolean): Promise<void> {
  if (sharedConnection?.state === HubConnectionState.Connected) {
    try {
      await sharedConnection.invoke('SendTyping', conversationId, isTyping);
    } catch {
      // Ignore transient typing failures
    }
  }
}

export async function invokeMarkAsRead(conversationId: string, messageId: string): Promise<boolean> {
  if (sharedConnection?.state === HubConnectionState.Connected) {
    try {
      await sharedConnection.invoke('MarkAsRead', conversationId, messageId);
      return true;
    } catch {
      return false;
    }
  }
  return false;
}

export function appendMessageToCache(
  queryClient: ReturnType<typeof useQueryClient>,
  message: MessageItem,
): void {
  queryClient.setQueryData<InfiniteData<CursorPagedResponse<MessageItem>>>(
    ['messages', message.conversationId],
    (oldData) => {
      if (!oldData || oldData.pages.length === 0) {
        return oldData;
      }

      const alreadyExists = oldData.pages.some((page) =>
        page.items.some((item) => item.id === message.id),
      );
      if (alreadyExists) {
        return oldData;
      }

      const [firstPage, ...restPages] = oldData.pages;
      return {
        ...oldData,
        pages: [
          {
            ...firstPage,
            items: [message, ...firstPage.items],
          },
          ...restPages,
        ],
      };
    },
  );
}

export function upsertConversationInCache(
  queryClient: ReturnType<typeof useQueryClient>,
  conversation: ConversationItem,
): void {
  queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) => {
    const list = old ?? [];
    const exists = list.some((item) => item.id === conversation.id);
    const updated = exists
      ? list.map((item) => (item.id === conversation.id ? conversation : item))
      : [conversation, ...list];

    return [...updated].sort(
      (a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime(),
    );
  });
}

function invalidateFriendAndProfileCaches(
  queryClient: QueryClient,
  currentUserId: string | null | undefined,
  actorUserId?: string,
): void {
  void queryClient.invalidateQueries({ queryKey: friendQueryKeys.all });
  void queryClient.invalidateQueries({ queryKey: ['users', 'search'] });
  if (actorUserId) {
    void queryClient.invalidateQueries({ queryKey: userQueryKeys.profile(actorUserId) });
    void queryClient.invalidateQueries({ queryKey: userQueryKeys.friends(actorUserId) });
  }
  if (currentUserId) {
    void queryClient.invalidateQueries({ queryKey: userQueryKeys.profile(currentUserId) });
    void queryClient.invalidateQueries({ queryKey: userQueryKeys.friends(currentUserId) });
  }
}

export function syncCachesForIncomingNotification(
  queryClient: QueryClient,
  incoming: NotificationItem,
  currentUserId: string | null | undefined,
): { incremented: boolean; listCacheMissing: boolean } {
  const result = prependNotificationToCaches(queryClient, incoming);
  if (result.listCacheMissing) {
    void queryClient.invalidateQueries({ queryKey: notificationQueryKeys.unreadCount });
  }

  if (incoming.type === 'FriendRequest' || incoming.type === 'FriendAccepted') {
    invalidateFriendAndProfileCaches(queryClient, currentUserId, incoming.actor.id);
  }

  return result;
}

export function syncCachesForRemovedNotifications(
  queryClient: QueryClient,
  removedIds: string[],
  unreadCount: number,
  currentUserId: string | null | undefined,
): void {
  const removedSet = new Set(removedIds);
  const cachedItems = [
    ...(queryClient.getQueryData<InfiniteData<NotificationPagedResponse>>(
      notificationQueryKeys.list('all'),
    )?.pages.flatMap((page) => page.items) ?? []),
    ...(queryClient.getQueryData<InfiniteData<NotificationPagedResponse>>(
      notificationQueryKeys.list('unread'),
    )?.pages.flatMap((page) => page.items) ?? []),
  ];

  const removedFriendRequestActors = new Set(
    cachedItems
      .filter((item) => removedSet.has(item.id) && item.type === 'FriendRequest')
      .map((item) => item.actor.id),
  );

  removeNotificationsFromCaches(queryClient, removedIds, unreadCount);

  if (removedFriendRequestActors.size > 0) {
    void queryClient.invalidateQueries({ queryKey: friendQueryKeys.requests('received') });
    void queryClient.invalidateQueries({ queryKey: ['users', 'search'] });
    for (const actorId of removedFriendRequestActors) {
      void queryClient.invalidateQueries({ queryKey: userQueryKeys.profile(actorId) });
    }
    if (currentUserId) {
      void queryClient.invalidateQueries({ queryKey: userQueryKeys.profile(currentUserId) });
    }
  }
}

export function useSignalR(): void {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const navigateRef = useRef(navigate);
  const userId = useAuthStore((state) => state.user?.id ?? null);
  const typingTimeoutsRef = useRef<Map<string, number>>(new Map());

  useEffect(() => {
    navigateRef.current = navigate;
  }, [navigate]);

  useEffect(() => {
    if (!userId) {
      if (sharedConnection) {
        void sharedConnection.stop();
        sharedConnection = null;
      }
      useChatStore.getState().resetChatState();
      return;
    }

    const typingTimeouts = typingTimeoutsRef.current;

    const clearTypingForUser = (conversationId: string, typingUserId: string) => {
      const key = `${conversationId}:${typingUserId}`;
      const timer = typingTimeouts.get(key);
      if (timer !== undefined) {
        window.clearTimeout(timer);
        typingTimeouts.delete(key);
      }
      useChatStore.getState().setTyping(conversationId, typingUserId, false);
    };

    const connection = new HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/chatter`, {
        accessTokenFactory: resolveSignalRAccessToken,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
      .configureLogging(LogLevel.Warning)
      .build();

    sharedConnection = connection;

    connection.on('UserOnline', (onlineUserId: string) => {
      useChatStore.getState().setUserOnline(onlineUserId);
      queryClient.setQueriesData<FriendItem[]>(
        { queryKey: friendQueryKeys.all },
        (old) =>
          old?.map((friend) =>
            friend.id === onlineUserId ? { ...friend, isOnline: true } : friend,
          ),
      );
      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
        old?.map((conv) => ({
          ...conv,
          isOnline:
            !conv.isBlocked &&
            conv.type === 'Direct' &&
            conv.participants.some((p) => p.userId === onlineUserId)
              ? true
              : conv.isOnline,
          participants: conv.participants.map((p) =>
            p.userId === onlineUserId && !conv.isBlocked ? { ...p, isOnline: true } : p,
          ),
        })),
      );
    });

    connection.on('UserOffline', (offlineUserId: string, lastSeen: string) => {
      useChatStore.getState().setUserOffline(offlineUserId, lastSeen);
      queryClient.setQueriesData<FriendItem[]>(
        { queryKey: friendQueryKeys.all },
        (old) =>
          old?.map((friend) =>
            friend.id === offlineUserId ? { ...friend, isOnline: false, lastSeen } : friend,
          ),
      );
      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
        old?.map((conv) => ({
          ...conv,
          isOnline:
            conv.type === 'Direct' && conv.participants.some((p) => p.userId === offlineUserId)
              ? false
              : conv.isOnline,
          lastSeen:
            conv.type === 'Direct' && conv.participants.some((p) => p.userId === offlineUserId)
              ? lastSeen
              : conv.lastSeen,
          participants: conv.participants.map((p) =>
            p.userId === offlineUserId ? { ...p, isOnline: false, lastSeen } : p,
          ),
        })),
      );
    });

    connection.on('ReceiveMessage', (message: MessageItem) => {
      const currentUserId = useAuthStore.getState().user?.id;
      const isIncoming =
        !currentUserId || message.sender.id.toLowerCase() !== currentUserId.toLowerCase();
      const { isMobile, isTabletOrBelow } = getViewportFlags();
      const isActivelyViewed =
        isIncoming &&
        isConversationActivelyViewed({
          conversationId: message.conversationId,
          pathname: window.location.pathname,
          search: window.location.search,
          isMobile,
          isTabletOrBelow,
        });

      clearTypingForUser(message.conversationId, message.sender.id);
      appendMessageToCache(queryClient, message);

      let foundConversation = false;
      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) => {
        if (!old) {
          return old;
        }

        const updated = old.map((conv) => {
          if (conv.id !== message.conversationId) {
            return conv;
          }
          foundConversation = true;
          return {
            ...conv,
            updatedAt: message.createdAt,
            unreadCount: !isIncoming || isActivelyViewed ? 0 : conv.unreadCount + 1,
            lastMessage: {
              id: message.id,
              senderId: message.sender.id,
              senderName: message.sender.fullName,
              content: message.content,
              messageType: message.messageType,
              isDeleted: message.isDeleted,
              createdAt: message.createdAt,
            },
          };
        });

        return [...updated].sort(
          (a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime(),
        );
      });

      if (!foundConversation) {
        void queryClient.invalidateQueries({ queryKey: ['conversations'] });
      }

      if (isIncoming) {
        notifyIncomingMessage({
          message,
          queryClient,
          navigate: navigateRef.current,
        });
      }
    });

    connection.on('ReceiveNotification', (incoming: NotificationItem) => {
      const { incremented } = syncCachesForIncomingNotification(queryClient, incoming, userId);
      if (
        !useNotificationStore.getState().isBellPopoverOpen &&
        (incremented || !incoming.isRead)
      ) {
        const toastId = `notif-${incoming.id}`;
        const { isMobile } = getViewportFlags();
        mantineNotifications.hide(toastId);
        mantineNotifications.show({
          id: toastId,
          position: isMobile ? 'top-center' : 'bottom-left',
          autoClose: 5000,
          withBorder: true,
          message: createElement(NotificationToastContent, {
            notification: incoming,
            onClick: () => {
              mantineNotifications.hide(toastId);
              if (!incoming.isRead) {
                const rollbackContext = applyOptimisticMarkAsRead(queryClient, incoming.id);
                void notificationApi
                  .markAsRead(incoming.id)
                  .then((res) => {
                    queryClient.setQueryData(notificationQueryKeys.unreadCount, res);
                    void queryClient.invalidateQueries({ queryKey: notificationQueryKeys.all });
                  })
                  .catch((error) => {
                    rollbackOptimisticMarkAsRead(queryClient, rollbackContext);
                    mantineNotifications.show({
                      title: 'Không thể cập nhật thông báo',
                      message: extractApiErrorMessage(error, 'Vui lòng thử lại.'),
                      color: 'red',
                    });
                  });
              }
              navigateRef.current(getNotificationTargetUrl(incoming));
            },
          }),
        });
      }
    });

    connection.on('NotificationsRemoved', (removedIds: string[], unreadCount: number) => {
      syncCachesForRemovedNotifications(queryClient, removedIds, unreadCount, userId);
    });

    connection.on(
      'AiStreamStart',
      (conversationId: string, tempMessageId: string, botUserId: string) => {
        useChatStore.getState().startAiStream(conversationId, tempMessageId, botUserId);
      },
    );

    connection.on(
      'ReceiveAiChunk',
      (conversationId: string, tempMessageId: string, chunk: string) => {
        useChatStore.getState().appendAiChunk(conversationId, tempMessageId, chunk);
      },
    );

    connection.on(
      'AiStreamEnd',
      (conversationId: string, tempMessageId: string, savedMessage: MessageItem) => {
        const { isMobile, isTabletOrBelow } = getViewportFlags();
        const isActivelyViewed = isConversationActivelyViewed({
          conversationId,
          pathname: window.location.pathname,
          search: window.location.search,
          isMobile,
          isTabletOrBelow,
        });

        useChatStore.getState().endAiStream(conversationId, tempMessageId);
        appendMessageToCache(queryClient, savedMessage);

        let foundConversation = false;
        queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) => {
          if (!old) {
            return old;
          }
          const updated = old.map((conv) => {
            if (conv.id !== conversationId) {
              return conv;
            }
            foundConversation = true;
            return {
              ...conv,
              updatedAt: savedMessage.createdAt,
              unreadCount: isActivelyViewed ? 0 : conv.unreadCount + 1,
              lastMessage: {
                id: savedMessage.id,
                senderId: savedMessage.sender.id,
                senderName: savedMessage.sender.fullName,
                content: savedMessage.content,
                messageType: savedMessage.messageType,
                isDeleted: savedMessage.isDeleted,
                createdAt: savedMessage.createdAt,
              },
            };
          });
          return [...updated].sort(
            (a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime(),
          );
        });

        if (!foundConversation) {
          void queryClient.invalidateQueries({ queryKey: ['conversations'] });
        }

        notifyIncomingMessage({
          message: savedMessage,
          queryClient,
          navigate: navigateRef.current,
        });
      },
    );

    connection.on(
      'AiStreamError',
      (conversationId: string, tempMessageId: string, errorMessage: string) => {
        useChatStore.getState().failAiStream(conversationId, tempMessageId, errorMessage);
        mantineNotifications.show({
          title: 'BoxChatter AI',
          message: errorMessage,
          color: 'orange',
        });
      },
    );

    connection.on('MessageDeleted', (conversationId: string, messageId: string) => {
      queryClient.setQueryData<InfiniteData<CursorPagedResponse<MessageItem>>>(
        ['messages', conversationId],
        (oldData) => {
          if (!oldData) {
            return oldData;
          }
          return {
            ...oldData,
            pages: oldData.pages.map((page) => ({
              ...page,
              items: page.items.map((item) =>
                item.id === messageId
                  ? { ...item, isDeleted: true, content: null, mediaUrl: null }
                  : item,
              ),
            })),
          };
        },
      );

      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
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
    });

    connection.on(
      'MessageRead',
      (conversationId: string, readerId: string, messageId: string, readAt: string) => {
        const currentUserId = useAuthStore.getState().user?.id;
        const isCurrentReader =
          Boolean(currentUserId) && readerId.toLowerCase() === currentUserId!.toLowerCase();
        if (isCurrentReader) {
          dismissConversationNotice(conversationId);
        }
        queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
          old?.map((conv) => {
            if (conv.id !== conversationId) {
              return conv;
            }
            return {
              ...conv,
              unreadCount: isCurrentReader ? 0 : conv.unreadCount,
              participants: conv.participants.map((p) =>
                p.userId.toLowerCase() === readerId.toLowerCase()
                  ? { ...p, lastReadMessageId: messageId, lastReadAt: readAt }
                  : p,
              ),
            };
          }),
        );
      },
    );

    connection.on(
      'UserTyping',
      (conversationId: string, typingUserId: string, isTyping: boolean) => {
        const currentUserId = useAuthStore.getState().user?.id;
        if (typingUserId === currentUserId) {
          return;
        }

        const key = `${conversationId}:${typingUserId}`;
        const existingTimer = typingTimeouts.get(key);
        if (existingTimer !== undefined) {
          window.clearTimeout(existingTimer);
          typingTimeouts.delete(key);
        }

        useChatStore.getState().setTyping(conversationId, typingUserId, isTyping);

        if (isTyping) {
          const timeoutId = window.setTimeout(() => {
            useChatStore.getState().setTyping(conversationId, typingUserId, false);
            typingTimeouts.delete(key);
          }, 5000);
          typingTimeouts.set(key, timeoutId);
        }
      },
    );

    connection.on('ConversationCreated', (conversation: ConversationItem) => {
      upsertConversationInCache(queryClient, conversation);
      void invokeJoinConversation(conversation.id);
    });

    connection.on('ConversationUpdated', (conversation: ConversationItem) => {
      upsertConversationInCache(queryClient, conversation);
    });

    connection.on('ConversationThemeUpdated', (conversationId: string, themeColor: string) => {
      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
        old?.map((conv) => (conv.id === conversationId ? { ...conv, themeColor } : conv)),
      );
      queryClient.setQueryData<ConversationItem>(['conversation', conversationId], (old) =>
        old ? { ...old, themeColor } : old,
      );
    });

    connection.on('ConversationRemoved', (conversationId: string) => {
      queryClient.setQueryData<ConversationItem[]>(['conversations'], (old) =>
        old?.filter((conv) => conv.id !== conversationId),
      );
      const chatStore = useChatStore.getState();
      chatStore.closeWindow(conversationId);
      if (chatStore.activeConversationId === conversationId) {
        chatStore.setActiveConversation(null);
      }
    });

    connection.onreconnected(() => {
      useChatStore.getState().setSignalRConnected(true);
      void queryClient.invalidateQueries({ queryKey: ['conversations'] });
      void queryClient.invalidateQueries({ queryKey: friendQueryKeys.all });
      void queryClient.invalidateQueries({ queryKey: ['messages'] });
      void queryClient.invalidateQueries({ queryKey: notificationQueryKeys.all });
    });

    connection.onreconnecting(() => {
      useChatStore.getState().setSignalRConnected(false);
    });

    connection.onclose(() => {
      useChatStore.getState().setSignalRConnected(false);
    });

    let isDisposed = false;
    let started = false;
    const startTimer = window.setTimeout(() => {
      if (isDisposed) {
        return;
      }
      started = true;
      void connection
        .start()
        .then(() => {
          if (!isDisposed) {
            useChatStore.getState().setSignalRConnected(true);
          }
        })
        .catch(() => {
          if (!isDisposed) {
            useChatStore.getState().setSignalRConnected(false);
          }
        });
    }, 50);

    return () => {
      isDisposed = true;
      window.clearTimeout(startTimer);
      for (const timer of typingTimeouts.values()) {
        window.clearTimeout(timer);
      }
      typingTimeouts.clear();
      if (sharedConnection === connection) {
        sharedConnection = null;
      }
      useChatStore.getState().setSignalRConnected(false);
      if (started) {
        void connection.stop();
      }
    };
  }, [queryClient, userId]);
}

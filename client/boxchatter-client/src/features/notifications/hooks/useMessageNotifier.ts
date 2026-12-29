import { createElement, useEffect, useRef } from 'react';
import { notifications as mantineNotifications } from '@mantine/notifications';
import { type QueryClient, useQueryClient } from '@tanstack/react-query';
import { type NavigateFunction, useNavigate } from 'react-router-dom';
import { MessageToastContent } from '@/features/notifications/components/MessageToastContent';
import {
  getBrowserNotificationPermission,
  isWebPushSupported,
  registerNotificationServiceWorker,
  showBrowserMessageNotification,
  syncWebPushSubscription,
} from '@/features/notifications/utils/browserNotification';
import {
  formatMessageNoticeBody,
  getMessageToastId,
  INITIAL_UNREAD_TOAST_ID,
  isConversationActivelyViewed,
  isPageVisibleAndFocused,
  openConversationFromNotice,
} from '@/features/notifications/utils/messageNotificationHelpers';
import { playMessageNotificationSound } from '@/hooks/useNotificationSound';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { ConversationItem, MessageItem } from '@/types/chat';

const MOBILE_MEDIA_QUERY = '(max-width: 47.99em)';
const TABLET_MEDIA_QUERY = '(max-width: 74.99em)';
const BACKGROUND_REFRESH_THRESHOLD_MS = 30_000;

export function getViewportFlags(): { isMobile: boolean; isTabletOrBelow: boolean } {
  if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
    return { isMobile: false, isTabletOrBelow: false };
  }

  return {
    isMobile: window.matchMedia(MOBILE_MEDIA_QUERY).matches,
    isTabletOrBelow: window.matchMedia(TABLET_MEDIA_QUERY).matches,
  };
}

export function dismissConversationNotice(conversationId: string): void {
  if (!conversationId) {
    return;
  }

  mantineNotifications.hide(getMessageToastId(conversationId));
}

export function dismissInitialUnreadNotice(): void {
  mantineNotifications.hide(INITIAL_UNREAD_TOAST_ID);
}

export function notifyIncomingMessage({
  message,
  queryClient,
  navigate,
}: {
  message: MessageItem;
  queryClient: QueryClient;
  navigate: NavigateFunction;
}): void {
  const currentUserId = useAuthStore.getState().user?.id;
  if (message.sender.id === currentUserId || message.messageType === 'System') {
    return;
  }

  const { isMobile, isTabletOrBelow } = getViewportFlags();
  const pathname = typeof window !== 'undefined' ? window.location.pathname : '/';
  const search = typeof window !== 'undefined' ? window.location.search : '';

  if (
    isConversationActivelyViewed({
      conversationId: message.conversationId,
      pathname,
      search,
      isMobile,
      isTabletOrBelow,
    })
  ) {
    dismissConversationNotice(message.conversationId);
    return;
  }

  playMessageNotificationSound();

  const conversations = queryClient.getQueryData<ConversationItem[]>(['conversations']);
  const conversation = conversations?.find((c) => c.id === message.conversationId);
  const senderName = message.sender.fullName || message.sender.username;
  const title =
    conversation?.type === 'Group'
      ? `${senderName} · ${conversation.displayName}`
      : conversation?.displayName || senderName;
  const avatarUrl =
    conversation?.type === 'Group'
      ? conversation.displayAvatar ?? message.sender.avatarUrl
      : message.sender.avatarUrl;
  const body = formatMessageNoticeBody(message);

  const notifPrefs = useNotificationStore.getState();

  if (notifPrefs.isMessageToastEnabled) {
    const toastId = getMessageToastId(message.conversationId);
    mantineNotifications.show({
      id: toastId,
      position: isMobile ? 'top-center' : 'bottom-left',
      autoClose: 5000,
      withBorder: true,
      message: createElement(MessageToastContent, {
        title,
        body,
        avatarUrl,
        onClick: () => {
          dismissConversationNotice(message.conversationId);
          openConversationFromNotice({
            conversationId: message.conversationId,
            pathname: window.location.pathname,
            search: window.location.search,
            isMobile: getViewportFlags().isMobile,
            navigate,
          });
        },
      }),
    });
  }

  if (!isPageVisibleAndFocused() && notifPrefs.isBrowserNotificationEnabled) {
    void showBrowserMessageNotification({
      title,
      body,
      icon: avatarUrl,
      conversationId: message.conversationId,
    });
  }
}

export function useMessageNotifier(): void {
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const navigateRef = useRef(navigate);
  const userId = useAuthStore((state) => state.user?.id ?? null);
  const isBrowserNotificationEnabled = useNotificationStore(
    (state) => state.isBrowserNotificationEnabled,
  );
  const hiddenAtRef = useRef<number | null>(null);

  useEffect(() => {
    navigateRef.current = navigate;
  }, [navigate]);

  useEffect(() => {
    if (!userId) {
      return;
    }

    if (
      isWebPushSupported() &&
      getBrowserNotificationPermission() === 'granted' &&
      isBrowserNotificationEnabled
    ) {
      void syncWebPushSubscription(userId);
    } else if (typeof navigator !== 'undefined' && 'serviceWorker' in navigator) {
      void registerNotificationServiceWorker();
    }
  }, [userId, isBrowserNotificationEnabled]);

  useEffect(() => {
    if (!userId || typeof navigator === 'undefined' || !('serviceWorker' in navigator)) {
      return;
    }

    const handleServiceWorkerMessage = (event: MessageEvent) => {
      const data = event.data as { type?: string; conversationId?: string; url?: string } | null;
      if (!data?.type) {
        return;
      }

      if (data.type === 'OPEN_CONVERSATION') {
        const conversationId = data.conversationId;
        void queryClient.invalidateQueries({ queryKey: ['conversations'] });

        if (conversationId) {
          void queryClient.invalidateQueries({ queryKey: ['messages', conversationId] });
          dismissConversationNotice(conversationId);
          const { isMobile } = getViewportFlags();
          if (isMobile) {
            navigateRef.current(`/messages?conv=${encodeURIComponent(conversationId)}`);
          } else if (window.location.pathname.startsWith('/messages')) {
            useChatStore.getState().setActiveConversation(conversationId);
            if (window.location.search) {
              navigateRef.current('/messages', { replace: true });
            }
          } else {
            navigateRef.current(`/messages?conv=${encodeURIComponent(conversationId)}`);
          }
        } else if (data.url) {
          navigateRef.current(data.url);
        }
        return;
      }

      if (
        data.type === 'PUSH_SUBSCRIPTION_CHANGED' &&
        useNotificationStore.getState().isBrowserNotificationEnabled
      ) {
        void syncWebPushSubscription(userId, true);
      }
    };

    navigator.serviceWorker.addEventListener('message', handleServiceWorkerMessage);
    return () => {
      navigator.serviceWorker.removeEventListener('message', handleServiceWorkerMessage);
    };
  }, [queryClient, userId]);

  useEffect(() => {
    if (!userId || typeof document === 'undefined') {
      return;
    }

    const handleVisibilityChange = () => {
      if (document.visibilityState === 'hidden') {
        hiddenAtRef.current = Date.now();
        return;
      }

      const hiddenDuration = hiddenAtRef.current ? Date.now() - hiddenAtRef.current : 0;
      hiddenAtRef.current = null;
      const isSignalRConnected = useChatStore.getState().isSignalRConnected;

      if (hiddenDuration >= BACKGROUND_REFRESH_THRESHOLD_MS || !isSignalRConnected) {
        void queryClient.invalidateQueries({ queryKey: ['conversations'] });
        const chatState = useChatStore.getState();
        const openIds = new Set<string>(chatState.openWindows);
        if (chatState.activeConversationId) {
          openIds.add(chatState.activeConversationId);
        }
        for (const convId of openIds) {
          void queryClient.invalidateQueries({ queryKey: ['messages', convId] });
        }
      }
    };

    document.addEventListener('visibilitychange', handleVisibilityChange);
    return () => {
      document.removeEventListener('visibilitychange', handleVisibilityChange);
    };
  }, [queryClient, userId]);
}

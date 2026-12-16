import { createElement, useEffect } from 'react';
import { notifications as mantineNotifications } from '@mantine/notifications';
import { useLocation, useNavigate } from 'react-router-dom';
import { useConversations } from '@/features/chat/hooks/useChat';
import { MessageToastContent } from '@/features/notifications/components/MessageToastContent';
import {
  dismissInitialUnreadNotice,
  getViewportFlags,
} from '@/features/notifications/hooks/useMessageNotifier';
import {
  buildInitialUnreadSummary,
  INITIAL_UNREAD_TOAST_ID,
  openConversationFromNotice,
} from '@/features/notifications/utils/messageNotificationHelpers';
import { useAuthStore } from '@/stores/useAuthStore';
import { useNotificationStore } from '@/stores/useNotificationStore';

export function useInitialUnreadNotice(): void {
  const location = useLocation();
  const navigate = useNavigate();
  const userId = useAuthStore((state) => state.user?.id ?? null);
  const initialUnreadNoticeUserId = useNotificationStore(
    (state) => state.initialUnreadNoticeUserId,
  );
  const setInitialUnreadNoticeUserId = useNotificationStore(
    (state) => state.setInitialUnreadNoticeUserId,
  );
  const isMessageToastEnabled = useNotificationStore((state) => state.isMessageToastEnabled);

  const { data: conversations, isSuccess } = useConversations();

  useEffect(() => {
    if (!conversations) {
      return;
    }
    const totalUnread = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);
    if (totalUnread === 0) {
      dismissInitialUnreadNotice();
    }
  }, [conversations]);

  useEffect(() => {
    if (!userId || !isSuccess || !conversations) {
      return;
    }

    if (initialUnreadNoticeUserId === userId) {
      return;
    }

    setInitialUnreadNoticeUserId(userId);

    if (!isMessageToastEnabled) {
      return;
    }

    const queryConvId = location.pathname.startsWith('/messages')
      ? new URLSearchParams(location.search).get('conv')
      : null;

    const summary = buildInitialUnreadSummary(conversations, queryConvId);
    if (!summary || !summary.latestUnreadConversation) {
      return;
    }

    const targetConversation = summary.latestUnreadConversation;
    const { isMobile } = getViewportFlags();

    mantineNotifications.hide(INITIAL_UNREAD_TOAST_ID);
    mantineNotifications.show({
      id: INITIAL_UNREAD_TOAST_ID,
      position: isMobile ? 'top-center' : 'bottom-left',
      autoClose: 7000,
      withBorder: true,
      message: createElement(MessageToastContent, {
        title: 'Tin nhắn chưa đọc',
        body: summary.summaryText,
        avatarUrl: targetConversation.displayAvatar,
        onClick: () => {
          dismissInitialUnreadNotice();
          openConversationFromNotice({
            conversationId: targetConversation.id,
            pathname: window.location.pathname,
            search: window.location.search,
            isMobile: getViewportFlags().isMobile,
            navigate,
          });
        },
      }),
    });
  }, [
    conversations,
    initialUnreadNoticeUserId,
    isMessageToastEnabled,
    isSuccess,
    location.pathname,
    location.search,
    navigate,
    setInitialUnreadNoticeUserId,
    userId,
  ]);
}

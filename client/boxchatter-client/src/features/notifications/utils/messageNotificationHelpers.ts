import type { NavigateFunction } from 'react-router-dom';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem, MessageItem } from '@/types/chat';

export const MESSAGE_TOAST_ID_PREFIX = 'msg-conv-';
export const INITIAL_UNREAD_TOAST_ID = 'msg-initial-unread-catchup';

export function getMessageToastId(conversationId: string): string {
  return `${MESSAGE_TOAST_ID_PREFIX}${conversationId}`;
}

export function isPageVisibleAndFocused(): boolean {
  if (typeof document === 'undefined') {
    return false;
  }

  return document.visibilityState === 'visible' && document.hasFocus();
}

export interface ConversationViewContext {
  conversationId: string;
  pathname: string;
  search?: string;
  isMobile: boolean;
  isTabletOrBelow?: boolean;
}

export function isConversationActivelyViewed({
  conversationId,
  pathname,
  search = '',
  isMobile,
  isTabletOrBelow = false,
}: ConversationViewContext): boolean {
  if (!conversationId || !isPageVisibleAndFocused()) {
    return false;
  }

  const chatState = useChatStore.getState();

  if (pathname.startsWith('/messages')) {
    const queryConvId = new URLSearchParams(search).get('conv');
    const resolvedActiveId = queryConvId || chatState.activeConversationId;
    if (resolvedActiveId !== conversationId) {
      return false;
    }

    if (isMobile) {
      return chatState.isMobileThreadOpen;
    }

    return true;
  }

  if (isMobile) {
    return false;
  }

  if (chatState.minimizedWindows.includes(conversationId)) {
    return false;
  }

  const maxVisiblePopups = isTabletOrBelow ? 2 : 3;
  const visibleOpenWindows = chatState.openWindows.slice(-maxVisiblePopups);
  return visibleOpenWindows.includes(conversationId);
}

export function formatMessageNoticeBody(
  message: Pick<MessageItem, 'messageType' | 'content' | 'isDeleted'>,
): string {
  if (message.isDeleted) {
    return 'Tin nhắn đã được thu hồi';
  }

  const trimmedContent = message.content?.trim() ?? '';

  if (message.messageType === 'Image') {
    return trimmedContent || '[Hình ảnh]';
  }

  if (message.messageType === 'File') {
    return trimmedContent ? `📎 ${trimmedContent}` : '[Tệp đính kèm]';
  }

  if (message.messageType === 'Call') {
    return trimmedContent ? `📞 ${trimmedContent}` : '📞 Cuộc gọi thoại';
  }

  return trimmedContent || 'Tin nhắn mới';
}

export interface InitialUnreadSummary {
  totalUnread: number;
  unreadConversationCount: number;
  latestUnreadConversation: ConversationItem | null;
  summaryText: string;
}

export function buildInitialUnreadSummary(
  conversations: ConversationItem[],
  excludeConversationId?: string | null,
): InitialUnreadSummary | null {
  const unreadConversations = conversations
    .filter((conv) => conv.unreadCount > 0 && conv.id !== excludeConversationId)
    .sort((a, b) => new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime());

  if (unreadConversations.length === 0) {
    return null;
  }

  const totalUnread = unreadConversations.reduce((sum, conv) => sum + conv.unreadCount, 0);
  const latest = unreadConversations[0];
  const otherCount = unreadConversations.length - 1;

  const summaryText =
    otherCount > 0
      ? `Bạn có ${totalUnread} tin nhắn chưa đọc từ ${latest.displayName} và ${otherCount} cuộc trò chuyện khác`
      : `Bạn có ${totalUnread} tin nhắn chưa đọc từ ${latest.displayName}`;

  return {
    totalUnread,
    unreadConversationCount: unreadConversations.length,
    latestUnreadConversation: latest,
    summaryText,
  };
}

export interface OpenConversationFromNoticeOptions {
  conversationId: string;
  pathname: string;
  search?: string;
  isMobile: boolean;
  navigate: NavigateFunction;
}

export function openConversationFromNotice({
  conversationId,
  pathname,
  search = '',
  isMobile,
  navigate,
}: OpenConversationFromNoticeOptions): void {
  if (!conversationId) {
    return;
  }

  if (isMobile) {
    navigate(`/messages?conv=${encodeURIComponent(conversationId)}`);
    return;
  }

  if (pathname.startsWith('/messages')) {
    useChatStore.getState().setActiveConversation(conversationId);
    const hasConvParam = Boolean(new URLSearchParams(search).get('conv'));
    if (hasConvParam) {
      navigate('/messages', { replace: true });
    }
    return;
  }

  useChatStore.getState().openWindow(conversationId);
}

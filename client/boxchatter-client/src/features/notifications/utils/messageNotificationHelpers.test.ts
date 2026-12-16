import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  buildInitialUnreadSummary,
  formatMessageNoticeBody,
  isConversationActivelyViewed,
  openConversationFromNotice,
} from '@/features/notifications/utils/messageNotificationHelpers';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem } from '@/types/chat';

function makeConversation(
  id: string,
  displayName: string,
  unreadCount: number,
  updatedAt: string,
): ConversationItem {
  return {
    id,
    type: 'Direct',
    displayName,
    isOnline: true,
    unreadCount,
    updatedAt,
    participants: [],
  };
}

describe('messageNotificationHelpers', () => {
  beforeEach(() => {
    useChatStore.getState().resetChatState();
    Object.defineProperty(document, 'visibilityState', {
      configurable: true,
      value: 'visible',
    });
    vi.spyOn(document, 'hasFocus').mockReturnValue(true);
  });

  it('detects actively viewed conversation on desktop /messages', () => {
    useChatStore.getState().setActiveConversation('conv-1');

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/messages',
        isMobile: false,
      }),
    ).toBe(true);

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-2',
        pathname: '/messages',
        isMobile: false,
      }),
    ).toBe(false);
  });

  it('requires isMobileThreadOpen to be true on mobile /messages', () => {
    useChatStore.getState().setActiveConversation('conv-1');
    useChatStore.getState().setMobileThreadOpen(false);

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/messages',
        isMobile: true,
      }),
    ).toBe(false);

    useChatStore.getState().setMobileThreadOpen(true);

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/messages',
        isMobile: true,
      }),
    ).toBe(true);
  });

  it('respects tablet maxVisiblePopups=2 and minimized windows in FloatingChatDock', () => {
    useChatStore.getState().openWindow('conv-1');
    useChatStore.getState().openWindow('conv-2');
    useChatStore.getState().openWindow('conv-3');

    // Desktop shows 3 popups
    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/',
        isMobile: false,
        isTabletOrBelow: false,
      }),
    ).toBe(true);

    // Tablet shows only the latest 2 popups (conv-2, conv-3)
    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/',
        isMobile: false,
        isTabletOrBelow: true,
      }),
    ).toBe(false);

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-3',
        pathname: '/',
        isMobile: false,
        isTabletOrBelow: true,
      }),
    ).toBe(true);

    useChatStore.getState().minimizeWindow('conv-3');
    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-3',
        pathname: '/',
        isMobile: false,
        isTabletOrBelow: true,
      }),
    ).toBe(false);
  });

  it('returns false when document is hidden or unfocused', () => {
    useChatStore.getState().setActiveConversation('conv-1');
    vi.spyOn(document, 'hasFocus').mockReturnValue(false);

    expect(
      isConversationActivelyViewed({
        conversationId: 'conv-1',
        pathname: '/messages',
        isMobile: false,
      }),
    ).toBe(false);
  });

  it('formats message notice preview bodies correctly', () => {
    expect(
      formatMessageNoticeBody({ messageType: 'Image', content: null, isDeleted: false }),
    ).toBe('[Hình ảnh]');
    expect(
      formatMessageNoticeBody({ messageType: 'File', content: 'spec.pdf', isDeleted: false }),
    ).toBe('📎 spec.pdf');
    expect(
      formatMessageNoticeBody({ messageType: 'Text', content: '  Xin chào  ', isDeleted: false }),
    ).toBe('Xin chào');
  });

  it('builds initial unread summary excluding already opened conversation', () => {
    const list = [
      makeConversation('c1', 'Minh Anh', 2, '2026-12-16T10:00:00Z'),
      makeConversation('c2', 'Hùng', 3, '2026-12-16T11:00:00Z'),
    ];

    const fullSummary = buildInitialUnreadSummary(list);
    expect(fullSummary?.totalUnread).toBe(5);
    expect(fullSummary?.latestUnreadConversation?.id).toBe('c2');
    expect(fullSummary?.summaryText).toContain('5 tin nhắn chưa đọc từ Hùng và 1 cuộc trò chuyện khác');

    const excludedSummary = buildInitialUnreadSummary(list, 'c2');
    expect(excludedSummary?.totalUnread).toBe(2);
    expect(excludedSummary?.summaryText).toBe('Bạn có 2 tin nhắn chưa đọc từ Minh Anh');
  });

  it('clears stale ?conv= query when opening another conversation on desktop /messages', () => {
    const navigate = vi.fn();

    openConversationFromNotice({
      conversationId: 'conv-b',
      pathname: '/messages',
      search: '?conv=conv-a',
      isMobile: false,
      navigate,
    });

    expect(useChatStore.getState().activeConversationId).toBe('conv-b');
    expect(navigate).toHaveBeenCalledWith('/messages', { replace: true });
  });
});

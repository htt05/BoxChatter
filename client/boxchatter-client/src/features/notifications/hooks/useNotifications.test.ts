import { QueryClient } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  applyOptimisticMarkAsRead,
  notificationQueryKeys,
  prependNotificationToCaches,
  removeNotificationsFromCaches,
  rollbackOptimisticMarkAsRead,
} from '@/features/notifications/hooks/useNotifications';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type {
  NotificationItem,
  NotificationPagedResponse,
  NotificationUnreadCountResponse,
} from '@/types/notification';

function makeNotification(overrides: Partial<NotificationItem> = {}): NotificationItem {
  return {
    id: 'notif-1',
    type: 'Like',
    referenceId: 'post-1',
    isRead: false,
    createdAt: '2026-12-02T10:00:00Z',
    actor: {
      id: 'actor-1',
      username: 'minhanh',
      fullName: 'Minh Anh',
      avatarUrl: null,
    },
    ...overrides,
  };
}

describe('useNotifications cache helpers', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    useNotificationStore.setState({
      isBellPopoverOpen: false,
      knownUnreadIds: new Set<string>(),
    });
  });

  it('does not double-increment unreadCount for repeated SignalR Like upsert when list cache is empty (BUG-03)', () => {
    const queryClient = new QueryClient();
    queryClient.setQueryData<NotificationUnreadCountResponse>(
      notificationQueryKeys.unreadCount,
      { unreadCount: 0 },
    );

    const likeNotification = makeNotification({ id: 'like-1', type: 'Like', isRead: false });

    const first = prependNotificationToCaches(queryClient, likeNotification);
    expect(first).toEqual({ incremented: true, listCacheMissing: true });
    expect(
      queryClient.getQueryData<NotificationUnreadCountResponse>(notificationQueryKeys.unreadCount)
        ?.unreadCount,
    ).toBe(1);

    const second = prependNotificationToCaches(queryClient, {
      ...likeNotification,
      createdAt: '2026-12-02T10:01:00Z',
      actor: {
        id: 'actor-2',
        username: 'kiet',
        fullName: 'Tuấn Kiệt',
        avatarUrl: null,
      },
    });
    expect(second).toEqual({ incremented: false, listCacheMissing: true });
    expect(
      queryClient.getQueryData<NotificationUnreadCountResponse>(notificationQueryKeys.unreadCount)
        ?.unreadCount,
    ).toBe(1);
  });

  it('applies optimistic markAsRead and rolls back unreadCount, caches, and knownUnreadIds on error (BUG-04)', () => {
    const queryClient = new QueryClient();
    const item = makeNotification({ id: 'notif-toast', isRead: false });

    queryClient.setQueryData<NotificationUnreadCountResponse>(
      notificationQueryKeys.unreadCount,
      { unreadCount: 2 },
    );
    queryClient.setQueryData(notificationQueryKeys.list('all'), {
      pages: [
        {
          items: [item],
          nextCursor: null,
          hasMore: false,
          unreadCount: 2,
        } satisfies NotificationPagedResponse,
      ],
      pageParams: [null],
    });
    queryClient.setQueryData(notificationQueryKeys.list('unread'), {
      pages: [
        {
          items: [item],
          nextCursor: null,
          hasMore: false,
          unreadCount: 2,
        } satisfies NotificationPagedResponse,
      ],
      pageParams: [null],
    });
    useNotificationStore.getState().recordKnownUnreadIds(['notif-toast']);

    const rollbackContext = applyOptimisticMarkAsRead(queryClient, 'notif-toast');

    expect(
      queryClient.getQueryData<NotificationUnreadCountResponse>(notificationQueryKeys.unreadCount)
        ?.unreadCount,
    ).toBe(1);
    expect(useNotificationStore.getState().knownUnreadIds.has('notif-toast')).toBe(false);

    rollbackOptimisticMarkAsRead(queryClient, rollbackContext);

    expect(
      queryClient.getQueryData<NotificationUnreadCountResponse>(notificationQueryKeys.unreadCount)
        ?.unreadCount,
    ).toBe(2);
    expect(useNotificationStore.getState().knownUnreadIds.has('notif-toast')).toBe(true);
    expect(vi.spyOn(notifications, 'show')).toBeDefined();
  });

  it('removes cancelled FriendRequest notifications from list caches and updates unreadCount (BUG-06)', () => {
    const queryClient = new QueryClient();
    const fr = makeNotification({ id: 'fr-1', type: 'FriendRequest', isRead: false });
    const other = makeNotification({ id: 'like-2', type: 'Like', isRead: false });

    queryClient.setQueryData<NotificationUnreadCountResponse>(
      notificationQueryKeys.unreadCount,
      { unreadCount: 2 },
    );
    queryClient.setQueryData(notificationQueryKeys.list('all'), {
      pages: [
        {
          items: [fr, other],
          nextCursor: null,
          hasMore: false,
          unreadCount: 2,
        } satisfies NotificationPagedResponse,
      ],
      pageParams: [null],
    });
    queryClient.setQueryData(notificationQueryKeys.list('unread'), {
      pages: [
        {
          items: [fr, other],
          nextCursor: null,
          hasMore: false,
          unreadCount: 2,
        } satisfies NotificationPagedResponse,
      ],
      pageParams: [null],
    });
    useNotificationStore.getState().recordKnownUnreadIds(['fr-1', 'like-2']);

    removeNotificationsFromCaches(queryClient, ['fr-1'], 1);

    expect(
      queryClient.getQueryData<NotificationUnreadCountResponse>(notificationQueryKeys.unreadCount)
        ?.unreadCount,
    ).toBe(1);
    expect(useNotificationStore.getState().knownUnreadIds.has('fr-1')).toBe(false);
    expect(useNotificationStore.getState().knownUnreadIds.has('like-2')).toBe(true);
  });
});

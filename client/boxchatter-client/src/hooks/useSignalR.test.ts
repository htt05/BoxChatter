import { QueryClient } from '@tanstack/react-query';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { friendQueryKeys } from '@/features/friends/hooks/useFriends';
import { notificationQueryKeys } from '@/features/notifications/hooks/useNotifications';
import { userQueryKeys } from '@/features/profile/hooks/useProfile';
import {
  syncCachesForIncomingNotification,
  syncCachesForRemovedNotifications,
} from '@/hooks/useSignalR';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { NotificationItem } from '@/types/notification';

function createNotification(type: NotificationItem['type'], id = 'notif-1'): NotificationItem {
  return {
    id,
    type,
    referenceId: 'actor-1',
    isRead: false,
    createdAt: '2026-12-02T10:00:00Z',
    actor: {
      id: 'actor-1',
      username: 'megatronus',
      fullName: 'Hoang Thanh Tung',
      avatarUrl: null,
    },
  };
}

describe('useSignalR notification cache sync', () => {
  beforeEach(() => {
    useNotificationStore.getState().clearKnownUnreadIds();
  });

  it('invalidates friend, search, and profile caches for FriendAccepted notifications (SYS-BUG-02)', () => {
    const queryClient = new QueryClient();
    const invalidateSpy = vi.spyOn(queryClient, 'invalidateQueries');

    syncCachesForIncomingNotification(queryClient, createNotification('FriendAccepted'), 'me-1');

    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: friendQueryKeys.all });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: ['users', 'search'] });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.profile('actor-1') });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.friends('actor-1') });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.profile('me-1') });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.friends('me-1') });
  });

  it('invalidates friend and profile caches for FriendRequest notifications (SYS-BUG-02)', () => {
    const queryClient = new QueryClient();
    const invalidateSpy = vi.spyOn(queryClient, 'invalidateQueries');

    syncCachesForIncomingNotification(queryClient, createNotification('FriendRequest'), 'me-1');

    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: friendQueryKeys.all });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.profile('actor-1') });
  });

  it('does not invalidate friend caches for Like notifications', () => {
    const queryClient = new QueryClient();
    const invalidateSpy = vi.spyOn(queryClient, 'invalidateQueries');

    syncCachesForIncomingNotification(queryClient, createNotification('Like'), 'me-1');

    expect(invalidateSpy).not.toHaveBeenCalledWith({ queryKey: friendQueryKeys.all });
    expect(invalidateSpy).not.toHaveBeenCalledWith({
      queryKey: userQueryKeys.profile('actor-1'),
    });
  });

  it('invalidates received friend requests and actor profile when a FriendRequest notification is removed', () => {
    const queryClient = new QueryClient();
    queryClient.setQueryData(notificationQueryKeys.list('all'), {
      pages: [
        {
          items: [createNotification('FriendRequest', 'notif-fr-1')],
          nextCursor: null,
          hasMore: false,
          unreadCount: 1,
        },
      ],
      pageParams: [null],
    });
    const invalidateSpy = vi.spyOn(queryClient, 'invalidateQueries');

    syncCachesForRemovedNotifications(queryClient, ['notif-fr-1'], 0, 'me-1');

    expect(invalidateSpy).toHaveBeenCalledWith({
      queryKey: friendQueryKeys.requests('received'),
    });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.profile('actor-1') });
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: userQueryKeys.profile('me-1') });
  });
});

import { QueryClient } from '@tanstack/react-query';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { friendQueryKeys } from '@/features/friends/hooks/useFriends';
import { notificationQueryKeys } from '@/features/notifications/hooks/useNotifications';
import { userQueryKeys } from '@/features/profile/hooks/useProfile';
import {
  appendMessageToCache,
  markMessageDeletedInCache,
  syncCachesForIncomingNotification,
  syncCachesForRemovedNotifications,
} from '@/hooks/useSignalR';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { MessageItem } from '@/types/chat';
import type { NotificationItem } from '@/types/notification';
import type { CursorPagedResponse } from '@/types/post';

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

  it('prepends incoming message to existing cache and deduplicates duplicates', () => {
    const queryClient = new QueryClient();
    const initialMsg: MessageItem = {
      id: 'msg-1',
      conversationId: 'conv-1',
      sender: { id: 'u-1', username: 'alice', fullName: 'Alice', avatarUrl: null },
      content: 'Hello',
      mediaUrl: null,
      messageType: 'Text',
      isDeleted: false,
      deletedAt: null,
      createdAt: '2026-12-17T06:00:00Z',
    };
    const newMsg: MessageItem = { ...initialMsg, id: 'msg-2', content: 'World' };

    queryClient.setQueryData(
      ['messages', 'conv-1'],
      {
        pages: [{ items: [initialMsg], nextCursor: null, hasMore: false }] satisfies CursorPagedResponse<MessageItem>[],
        pageParams: [undefined],
      },
    );

    appendMessageToCache(queryClient, newMsg);
    appendMessageToCache(queryClient, newMsg);

    const updated = queryClient.getQueryData<{ pages: CursorPagedResponse<MessageItem>[] }>([
      'messages',
      'conv-1',
    ]);
    expect(updated?.pages[0].items.map((m) => m.id)).toEqual(['msg-2', 'msg-1']);
  });

  it('invalidates conversation messages query when cache is not yet populated', () => {
    const queryClient = new QueryClient();
    const invalidateSpy = vi.spyOn(queryClient, 'invalidateQueries');
    const incomingMsg: MessageItem = {
      id: 'msg-1',
      conversationId: 'conv-missing',
      sender: { id: 'u-1', username: 'alice', fullName: 'Alice', avatarUrl: null },
      content: 'Hello',
      mediaUrl: null,
      messageType: 'Text',
      isDeleted: false,
      deletedAt: null,
      createdAt: '2026-12-17T06:00:00Z',
    };

    appendMessageToCache(queryClient, incomingMsg);

    expect(invalidateSpy).toHaveBeenCalledWith({
      queryKey: ['messages', 'conv-missing'],
    });
  });

  it('marks recalled message and nested replyToMessage previews deleted on MessageDeleted', () => {
    const queryClient = new QueryClient();
    const originalMsg: MessageItem = {
      id: 'msg-orig',
      conversationId: 'conv-1',
      sender: { id: 'u-1', username: 'alice', fullName: 'Alice', avatarUrl: null },
      content: 'Secret photo',
      mediaUrl: 'https://cdn.example.com/secret.png',
      messageType: 'Image',
      isDeleted: false,
      deletedAt: null,
      createdAt: '2026-12-17T06:00:00Z',
    };
    const replyMsg: MessageItem = {
      id: 'msg-reply',
      conversationId: 'conv-1',
      sender: { id: 'u-2', username: 'bob', fullName: 'Bob', avatarUrl: null },
      content: 'Nice pic!',
      mediaUrl: null,
      messageType: 'Text',
      isDeleted: false,
      deletedAt: null,
      createdAt: '2026-12-17T06:01:00Z',
      replyToMessage: {
        id: 'msg-orig',
        senderId: 'u-1',
        senderName: 'Alice',
        content: 'Secret photo',
        mediaUrl: 'https://cdn.example.com/secret.png',
        messageType: 'Image',
        isDeleted: false,
      },
    };

    queryClient.setQueryData(
      ['messages', 'conv-1'],
      {
        pages: [
          { items: [replyMsg, originalMsg], nextCursor: null, hasMore: false },
        ] satisfies CursorPagedResponse<MessageItem>[],
        pageParams: [undefined],
      },
    );

    markMessageDeletedInCache(queryClient, 'conv-1', 'msg-orig');

    const updated = queryClient.getQueryData<{ pages: CursorPagedResponse<MessageItem>[] }>([
      'messages',
      'conv-1',
    ]);
    const items = updated?.pages[0].items ?? [];
    const updatedOriginal = items.find((m) => m.id === 'msg-orig');
    const updatedReply = items.find((m) => m.id === 'msg-reply');

    expect(updatedOriginal?.isDeleted).toBe(true);
    expect(updatedOriginal?.content).toBeNull();
    expect(updatedOriginal?.mediaUrl).toBeNull();

    expect(updatedReply?.isDeleted).toBe(false);
    expect(updatedReply?.replyToMessage?.isDeleted).toBe(true);
    expect(updatedReply?.replyToMessage?.content).toBeNull();
    expect(updatedReply?.replyToMessage?.mediaUrl).toBeNull();
  });

  it('replaces matching optimistic message when confirmed SignalR message arrives first', () => {
    const queryClient = new QueryClient();
    const optimisticMsg: MessageItem = {
      id: 'optimistic-123',
      conversationId: 'conv-1',
      sender: { id: 'u-1', username: 'alice', fullName: 'Alice', avatarUrl: null },
      content: 'Fast message',
      mediaUrl: null,
      messageType: 'Text',
      isDeleted: false,
      deletedAt: null,
      createdAt: '2026-12-17T06:00:00Z',
    };
    const confirmedMsg: MessageItem = {
      ...optimisticMsg,
      id: 'server-msg-123',
      createdAt: '2026-12-17T06:00:01Z',
    };

    queryClient.setQueryData(
      ['messages', 'conv-1'],
      {
        pages: [{ items: [optimisticMsg], nextCursor: null, hasMore: false }] satisfies CursorPagedResponse<MessageItem>[],
        pageParams: [undefined],
      },
    );

    appendMessageToCache(queryClient, confirmedMsg);

    const updated = queryClient.getQueryData<{ pages: CursorPagedResponse<MessageItem>[] }>([
      'messages',
      'conv-1',
    ]);
    expect(updated?.pages[0].items.map((m) => m.id)).toEqual(['server-msg-123']);
  });
});

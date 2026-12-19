import { describe, expect, it } from 'vitest';
import {
  getNotificationActionText,
  getNotificationTargetUrl,
} from '@/features/notifications/utils/notificationHelpers';
import type { NotificationItem } from '@/types/notification';

const baseActor = {
  id: 'actor-123',
  username: 'alice',
  fullName: 'Alice',
  avatarUrl: null,
};

describe('notificationHelpers', () => {
  it('maps FriendRequest and FriendAccepted to actor profile URL', () => {
    const req: NotificationItem = {
      id: 'n1',
      type: 'FriendRequest',
      referenceId: 'actor-123',
      isRead: false,
      createdAt: '2026-12-02T10:00:00Z',
      actor: baseActor,
    };
    const acc: NotificationItem = {
      ...req,
      id: 'n2',
      type: 'FriendAccepted',
    };

    expect(getNotificationTargetUrl(req)).toBe('/profile/actor-123');
    expect(getNotificationTargetUrl(acc)).toBe('/profile/actor-123');
    expect(getNotificationActionText('FriendRequest')).toContain('lời mời kết bạn');
    expect(getNotificationActionText('FriendAccepted')).toContain('chấp nhận');
  });

  it('maps Like, Comment, and CommentReply to post detail URL with optional commentId', () => {
    const like: NotificationItem = {
      id: 'n3',
      type: 'Like',
      referenceId: 'post-1',
      secondaryReferenceId: null,
      isRead: false,
      createdAt: '2026-12-02T10:00:00Z',
      actor: baseActor,
    };
    const reply: NotificationItem = {
      id: 'n4',
      type: 'CommentReply',
      referenceId: 'post-1',
      secondaryReferenceId: 'cmt-99',
      isRead: false,
      createdAt: '2026-12-02T10:00:00Z',
      actor: baseActor,
    };

    expect(getNotificationTargetUrl(like)).toBe('/posts/post-1');
    expect(getNotificationTargetUrl(reply)).toBe('/posts/post-1?commentId=cmt-99');
  });

  it('maps MissedCall to conversation URL with missed call text', () => {
    const missed: NotificationItem = {
      id: 'n5',
      type: 'MissedCall',
      referenceId: 'conv-42',
      secondaryReferenceId: 'call-9',
      isRead: false,
      createdAt: '2026-12-19T12:00:00Z',
      actor: baseActor,
    };

    expect(getNotificationTargetUrl(missed)).toBe('/messages?conv=conv-42');
    expect(getNotificationActionText('MissedCall')).toContain('gọi nhỡ');
  });
});

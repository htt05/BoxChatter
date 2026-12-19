import type { NotificationItem, NotificationType } from '@/types/notification';

export function getNotificationActionText(type: NotificationType): string {
  switch (type) {
    case 'FriendRequest':
      return 'đã gửi cho bạn một lời mời kết bạn.';
    case 'FriendAccepted':
      return 'đã chấp nhận lời mời kết bạn của bạn.';
    case 'Like':
      return 'đã thích bài viết của bạn.';
    case 'Comment':
      return 'đã bình luận về bài viết của bạn.';
    case 'CommentReply':
      return 'đã trả lời bình luận của bạn.';
    case 'MissedCall':
      return 'đã gọi nhỡ cho bạn.';
  }
}

export function getNotificationTargetUrl(notification: NotificationItem): string {
  switch (notification.type) {
    case 'FriendRequest':
    case 'FriendAccepted':
      return `/profile/${notification.actor.id}`;
    case 'MissedCall':
      return `/messages?conv=${encodeURIComponent(notification.referenceId)}`;
    case 'Like':
    case 'Comment':
    case 'CommentReply': {
      const basePath = `/posts/${notification.referenceId}`;
      if (notification.secondaryReferenceId) {
        return `${basePath}?commentId=${encodeURIComponent(notification.secondaryReferenceId)}`;
      }
      return basePath;
    }
  }
}

export function isRecentNotification(createdAtIso: string): boolean {
  const trimmed = createdAtIso.trim();
  if (!trimmed) {
    return false;
  }
  const hasTz = /(?:Z|[+-]\d{2}:\d{2})$/i.test(trimmed);
  const date = new Date(hasTz ? trimmed : `${trimmed}Z`);
  if (Number.isNaN(date.getTime())) {
    return false;
  }
  return Date.now() - date.getTime() < 24 * 60 * 60 * 1000;
}

export type NotificationType =
  | 'FriendRequest'
  | 'FriendAccepted'
  | 'Like'
  | 'Comment'
  | 'CommentReply'
  | 'MissedCall';

export interface NotificationActor {
  id: string;
  username: string;
  fullName: string;
  avatarUrl?: string | null;
}

export interface NotificationItem {
  id: string;
  type: NotificationType;
  referenceId: string;
  secondaryReferenceId?: string | null;
  isRead: boolean;
  createdAt: string;
  actor: NotificationActor;
}

export interface NotificationPagedResponse {
  items: NotificationItem[];
  nextCursor?: string | null;
  hasMore: boolean;
  unreadCount: number;
}

export interface NotificationUnreadCountResponse {
  unreadCount: number;
}

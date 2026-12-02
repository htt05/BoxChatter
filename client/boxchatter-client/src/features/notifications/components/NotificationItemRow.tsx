import { Box, Text, UnstyledButton } from '@mantine/core';
import { Heart, MessageCircle, Reply, UserCheck, UserPlus } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { formatFullDateTime, formatRelativeTime } from '@/features/feed/utils/dateTime';
import classes from '@/features/notifications/components/NotificationBell.module.css';
import { getNotificationActionText } from '@/features/notifications/utils/notificationHelpers';
import type { NotificationItem, NotificationType } from '@/types/notification';

interface NotificationItemRowProps {
  notification: NotificationItem;
  avatarSize?: number;
  onClick: (notification: NotificationItem) => void;
}

function getTypeBadgeMeta(type: NotificationType) {
  switch (type) {
    case 'Like':
      return { icon: <Heart size={11} fill="currentColor" />, className: classes.typeLike };
    case 'Comment':
      return { icon: <MessageCircle size={11} />, className: classes.typeComment };
    case 'CommentReply':
      return { icon: <Reply size={11} />, className: classes.typeReply };
    case 'FriendAccepted':
      return { icon: <UserCheck size={11} />, className: classes.typeFriendAccepted };
    case 'FriendRequest':
    default:
      return { icon: <UserPlus size={11} />, className: classes.typeFriendRequest };
  }
}

export function NotificationItemRow({
  notification,
  avatarSize = 38,
  onClick,
}: NotificationItemRowProps) {
  const badge = getTypeBadgeMeta(notification.type);

  return (
    <UnstyledButton
      className={`${classes.notifRow} ${!notification.isRead ? classes.notifRowUnread : ''}`}
      onClick={() => onClick(notification)}
    >
      <Box className={classes.avatarBox}>
        <UserAvatar
          src={notification.actor.avatarUrl}
          name={notification.actor.fullName}
          size={avatarSize}
        />
        <span className={`${classes.typeBadge} ${badge.className}`}>{badge.icon}</span>
      </Box>

      <Box flex={1} style={{ minWidth: 0 }}>
        <Text size="sm" lh={1.4} lineClamp={3}>
          <Text span fw={600}>
            {notification.actor.fullName}
          </Text>{' '}
          {getNotificationActionText(notification.type)}
        </Text>
        <Text
          size="xs"
          c={!notification.isRead ? 'blue' : 'dimmed'}
          fw={!notification.isRead ? 600 : 400}
          mt={2}
          title={formatFullDateTime(notification.createdAt)}
        >
          {formatRelativeTime(notification.createdAt)}
        </Text>
      </Box>

      {!notification.isRead && <span className={classes.unreadDot} title="Chưa đọc" />}
    </UnstyledButton>
  );
}

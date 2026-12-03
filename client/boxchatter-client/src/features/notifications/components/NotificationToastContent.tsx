import { Group, Text } from '@mantine/core';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { getNotificationActionText } from '@/features/notifications/utils/notificationHelpers';
import type { NotificationItem } from '@/types/notification';

interface NotificationToastContentProps {
  notification: NotificationItem;
  onClick: () => void;
}

export function NotificationToastContent({
  notification,
  onClick,
}: NotificationToastContentProps) {
  return (
    <Group
      gap="sm"
      wrap="nowrap"
      style={{ cursor: 'pointer' }}
      onClick={onClick}
    >
      <UserAvatar
        src={notification.actor.avatarUrl}
        name={notification.actor.fullName}
        size={32}
      />
      <Text size="xs" lineClamp={2}>
        <Text span fw={600}>
          {notification.actor.fullName}
        </Text>{' '}
        {getNotificationActionText(notification.type)}
      </Text>
    </Group>
  );
}

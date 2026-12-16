import { Box, Group, Text } from '@mantine/core';
import { UserAvatar } from '@/components/ui/UserAvatar';

interface MessageToastContentProps {
  title: string;
  body: string;
  avatarUrl?: string | null;
  onClick: () => void;
}

export function MessageToastContent({
  title,
  body,
  avatarUrl,
  onClick,
}: MessageToastContentProps) {
  return (
    <Group
      gap="sm"
      wrap="nowrap"
      style={{ cursor: 'pointer' }}
      onClick={onClick}
    >
      <UserAvatar src={avatarUrl} name={title} size={36} />
      <Box flex={1} style={{ minWidth: 0 }}>
        <Text size="xs" fw={700} truncate>
          {title}
        </Text>
        <Text size="xs" c="dimmed" lineClamp={2}>
          {body}
        </Text>
      </Box>
    </Group>
  );
}

import { Drawer, Stack, Text } from '@mantine/core';
import { GroupManagementContent } from '@/features/chat/components/GroupManagementContent';
import type { ConversationItem } from '@/types/chat';

interface GroupManagementDrawerProps {
  opened: boolean;
  onClose: () => void;
  conversation: ConversationItem;
  currentUserId: string;
}

export function GroupManagementDrawer({
  opened,
  onClose,
  conversation,
  currentUserId,
}: GroupManagementDrawerProps) {
  return (
    <Drawer
      opened={opened}
      onClose={onClose}
      position="right"
      size="sm"
      title={
        <Text fw={700} size="md">
          Thông tin nhóm
        </Text>
      }
    >
      <Stack gap="md">
        <Text size="sm" fw={600}>
          {conversation.displayName} ({conversation.participants.length} thành viên)
        </Text>
        <GroupManagementContent
          conversation={conversation}
          currentUserId={currentUserId}
          onLeftGroup={onClose}
        />
      </Stack>
    </Drawer>
  );
}

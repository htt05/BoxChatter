import { useState } from 'react';
import { Box, Group, Modal, ScrollArea, Stack, Text, TextInput, UnstyledButton } from '@mantine/core';
import { useDebouncedValue } from '@mantine/hooks';
import { Search } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useOpenDirectChat } from '@/features/chat/hooks/useChat';
import classes from '@/features/chat/components/Chat.module.css';
import { useFriends } from '@/features/friends/hooks/useFriends';
import { useChatStore } from '@/stores/useChatStore';

interface NewMessageModalProps {
  opened: boolean;
  onClose: () => void;
  onSelectConversation: (conversationId: string) => void;
}

export function NewMessageModal({
  opened,
  onClose,
  onSelectConversation,
}: NewMessageModalProps) {
  const [search, setSearch] = useState('');
  const [debounced] = useDebouncedValue(search, 250);
  const { data: friends = [], isLoading } = useFriends(debounced.trim() || undefined);
  const openDirectMutation = useOpenDirectChat();
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);

  const handleSelectFriend = async (friendId: string) => {
    const conversation = await openDirectMutation.mutateAsync(friendId);
    onSelectConversation(conversation.id);
    setSearch('');
    onClose();
  };

  return (
    <Modal opened={opened} onClose={onClose} title="Tin nhắn mới" size="sm">
      <Stack gap="sm">
        <TextInput
          id="new-message-friend-search"
          name="newMessageFriendSearch"
          placeholder="Tìm kiếm bạn bè để nhắn tin..."
          leftSection={<Search size={15} />}
          value={search}
          onChange={(event) => setSearch(event.currentTarget.value)}
        />

        <ScrollArea mah={280}>
          {isLoading ? (
            <Text size="xs" c="dimmed" ta="center" py="md">
              Đang tải danh sách bạn bè...
            </Text>
          ) : friends.length === 0 ? (
            <Text size="xs" c="dimmed" ta="center" py="md">
              Không tìm thấy bạn bè phù hợp
            </Text>
          ) : (
            <Stack gap={2}>
              {friends.map((friend) => {
                const isOnline = onlineUserIds.has(friend.id) || friend.isOnline;
                return (
                  <UnstyledButton
                    key={friend.id}
                    className={classes.convItem}
                    disabled={openDirectMutation.isPending}
                    onClick={() => void handleSelectFriend(friend.id)}
                  >
                    <Group gap="sm" wrap="nowrap">
                      <UserAvatar
                        src={friend.avatarUrl}
                        name={friend.fullName}
                        size={36}
                        showStatus
                        isOnline={isOnline}
                      />
                      <Box style={{ minWidth: 0 }}>
                        <Text size="sm" fw={600} truncate>
                          {friend.fullName}
                        </Text>
                        <Text size="xs" c="dimmed" truncate>
                          {isOnline ? 'Đang hoạt động' : `@${friend.username}`}
                        </Text>
                      </Box>
                    </Group>
                  </UnstyledButton>
                );
              })}
            </Stack>
          )}
        </ScrollArea>
      </Stack>
    </Modal>
  );
}

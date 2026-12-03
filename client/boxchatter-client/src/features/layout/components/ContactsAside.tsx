import { useState } from 'react';
import {
  AppShell,
  Badge,
  Box,
  Group,
  ScrollArea,
  Skeleton,
  Stack,
  Text,
  TextInput,
  UnstyledButton,
} from '@mantine/core';
import { useMediaQuery } from '@mantine/hooks';
import { Search, Sparkles } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useAiBotProfile, useOpenAiBotChat, useOpenDirectChat } from '@/features/chat/hooks/useChat';
import { useFriends } from '@/features/friends/hooks/useFriends';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useChatStore } from '@/stores/useChatStore';

export function ContactsAside() {
  const [filter, setFilter] = useState('');
  const navigate = useNavigate();
  const isCompactViewport = useMediaQuery('(max-width: 991px)');
  const { data: friends = [], isLoading } = useFriends();
  const { data: aiBot } = useAiBotProfile();
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);
  const openWindow = useChatStore((state) => state.openWindow);
  const openDirectMutation = useOpenDirectChat();
  const openAiBotMutation = useOpenAiBotChat();

  const normalized = filter.trim().toLowerCase();
  const friendsWithPresence = friends.map((friend) => ({
    ...friend,
    isOnline: onlineUserIds.has(friend.id) || friend.isOnline,
  }));

  const visibleFriends = (
    normalized
      ? friendsWithPresence.filter(
          (f) =>
            f.fullName.toLowerCase().includes(normalized) ||
            f.username.toLowerCase().includes(normalized),
        )
      : friendsWithPresence
  ).sort((a, b) => Number(b.isOnline) - Number(a.isOnline));

  const onlineCount = friendsWithPresence.filter((f) => f.isOnline).length;

  const handleOpenChat = async (friendId: string) => {
    const conversation = await openDirectMutation.mutateAsync(friendId);
    if (isCompactViewport) {
      navigate(`/messages?conv=${conversation.id}`);
    } else {
      openWindow(conversation.id);
    }
  };

  const handleOpenAiBot = async () => {
    const conversation = await openAiBotMutation.mutateAsync();
    if (isCompactViewport) {
      navigate(`/messages?conv=${conversation.id}`);
    } else {
      openWindow(conversation.id);
    }
  };

  return (
    <AppShell.Aside p="sm">
      <Stack gap="sm" h="100%">
        <Group justify="space-between" px={4}>
          <Text size="sm" fw={700} c="dimmed">
            Người liên hệ
          </Text>
          <Badge size="xs" variant="light" color={onlineCount > 0 ? 'green' : 'gray'}>
            {onlineCount} trực tuyến
          </Badge>
        </Group>

        <TextInput
          id="contacts-aside-filter"
          name="contactsFilter"
          placeholder="Lọc bạn bè..."
          size="xs"
          value={filter}
          onChange={(event) => setFilter(event.currentTarget.value)}
          leftSection={<Search size={13} />}
        />

        <ScrollArea flex={1} offsetScrollbars>
          {aiBot && !normalized && (
            <UnstyledButton
              className={classes.contactRow}
              onClick={() => void handleOpenAiBot()}
              mb={4}
            >
              <Group gap="sm" wrap="nowrap">
                <UserAvatar
                  src={aiBot.avatarUrl}
                  name={aiBot.fullName}
                  size={34}
                  showStatus
                  isOnline
                />
                <Box flex={1} style={{ minWidth: 0 }}>
                  <Group gap={6} wrap="nowrap">
                    <Text size="sm" fw={600} truncate>
                      {aiBot.fullName}
                    </Text>
                    <Badge
                      size="xs"
                      variant="light"
                      color="violet"
                      leftSection={<Sparkles size={10} />}
                    >
                      AI
                    </Badge>
                  </Group>
                  <Text size="xs" c="dimmed" truncate>
                    Trợ lý AI thông minh
                  </Text>
                </Box>
              </Group>
            </UnstyledButton>
          )}

          {isLoading ? (
            <Stack gap="xs">
              {Array.from({ length: 5 }).map((_, index) => (
                <Group key={index} gap="sm" px={4}>
                  <Skeleton height={34} circle />
                  <Skeleton height={12} flex={1} radius="xl" />
                </Group>
              ))}
            </Stack>
          ) : visibleFriends.length === 0 ? (
            <Text size="xs" c="dimmed" ta="center" py="lg">
              {friends.length === 0 ? 'Chưa có bạn bè nào' : 'Không tìm thấy liên hệ phù hợp'}
            </Text>
          ) : (
            <Stack gap={2}>
              {visibleFriends.map((friend) => (
                <UnstyledButton
                  key={friend.id}
                  className={classes.contactRow}
                  onClick={() => void handleOpenChat(friend.id)}
                >
                  <Group gap="sm" wrap="nowrap">
                    <UserAvatar
                      src={friend.avatarUrl}
                      name={friend.fullName}
                      size={34}
                      showStatus
                      isOnline={friend.isOnline}
                    />
                    <Box style={{ minWidth: 0 }}>
                      <Text size="sm" fw={500} truncate>
                        {friend.fullName}
                      </Text>
                      <Text size="xs" c="dimmed" truncate>
                        {friend.isOnline ? 'Đang hoạt động' : `@${friend.username}`}
                      </Text>
                    </Box>
                  </Group>
                </UnstyledButton>
              ))}
            </Stack>
          )}
        </ScrollArea>
      </Stack>
    </AppShell.Aside>
  );
}

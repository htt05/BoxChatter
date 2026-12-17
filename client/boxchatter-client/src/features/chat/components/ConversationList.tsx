import { useMemo, useState } from 'react';
import {
  ActionIcon,
  Badge,
  Box,
  Group,
  ScrollArea,
  SegmentedControl,
  Skeleton,
  Stack,
  Text,
  TextInput,
  Tooltip,
  UnstyledButton,
} from '@mantine/core';
import { useDebouncedValue } from '@mantine/hooks';
import { Search, Sparkles, SquarePen, Users, Volume2, VolumeX } from 'lucide-react';
import { UserAvatar } from '@/components/ui/UserAvatar';
import classes from '@/features/chat/components/Chat.module.css';
import { useAiBotProfile, useOpenAiBotChat } from '@/features/chat/hooks/useChat';
import { formatLastMessagePreview } from '@/features/chat/utils/chatHelpers';
import { formatRelativeTime } from '@/features/feed/utils/dateTime';
import { dismissConversationNotice } from '@/features/notifications/hooks/useMessageNotifier';
import { useNotificationSound } from '@/hooks/useNotificationSound';
import { useIsMobile } from '@/hooks/useResponsive';
import { useChatStore } from '@/stores/useChatStore';
import type { ConversationItem } from '@/types/chat';

type ConversationFilter = 'all' | 'unread' | 'group';

interface ConversationListProps {
  conversations: ConversationItem[];
  activeConversationId: string | null;
  currentUserId: string;
  isLoading: boolean;
  onSelectConversation: (conversationId: string) => void;
  onOpenNewMessage: () => void;
  onOpenCreateGroup: () => void;
}

export function ConversationList({
  conversations,
  activeConversationId,
  currentUserId,
  isLoading,
  onSelectConversation,
  onOpenNewMessage,
  onOpenCreateGroup,
}: ConversationListProps) {
  const isMobile = useIsMobile();
  const [search, setSearch] = useState('');
  const [debouncedSearch] = useDebouncedValue(search, 200);
  const [filter, setFilter] = useState<ConversationFilter>('all');
  const onlineUserIds = useChatStore((state) => state.onlineUserIds);
  const typingUsers = useChatStore((state) => state.typingUsers);
  const { isMuted, toggleMuted } = useNotificationSound();
  const { data: aiBot } = useAiBotProfile();
  const openAiBotMutation = useOpenAiBotChat();

  const existingAiConv = useMemo(
    () => conversations.find((c) => c.isBot || c.participants.some((p) => p.isBot)),
    [conversations],
  );

  const visibleConversations = useMemo(() => {
    const keyword = debouncedSearch.trim().toLowerCase();
    const filtered = conversations.filter((conv) => {
      if (filter === 'unread' && conv.unreadCount === 0) {
        return false;
      }
      if (filter === 'group' && conv.type !== 'Group') {
        return false;
      }
      if (!keyword) {
        return true;
      }
      return conv.displayName.toLowerCase().includes(keyword);
    });

    if (filter === 'all' && !keyword && existingAiConv) {
      return [existingAiConv, ...filtered.filter((c) => c.id !== existingAiConv.id)];
    }

    return filtered;
  }, [conversations, debouncedSearch, existingAiConv, filter]);

  return (
    <Box className={classes.paneConversations}>
      <Box p="sm" pb={8}>
        <Group justify="space-between" mb="xs">
          <Text size="xl" fw={700}>
            Tin nhắn
          </Text>
          <Group gap={6}>
            <Tooltip label={isMuted ? 'Bật âm thanh tin nhắn' : 'Tắt âm thanh tin nhắn'}>
              <ActionIcon
                variant={isMuted ? 'subtle' : 'light'}
                color={isMuted ? 'gray' : 'blue'}
                size={isMobile ? 40 : 'lg'}
                onClick={toggleMuted}
                aria-label={isMuted ? 'Bật âm thanh tin nhắn' : 'Tắt âm thanh tin nhắn'}
              >
                {isMuted ? <VolumeX size={16} /> : <Volume2 size={16} />}
              </ActionIcon>
            </Tooltip>
            <Tooltip label="Soạn tin nhắn mới">
              <ActionIcon
                variant="light"
                size={isMobile ? 40 : 'lg'}
                onClick={onOpenNewMessage}
                aria-label="Soạn tin nhắn mới"
              >
                <SquarePen size={16} />
              </ActionIcon>
            </Tooltip>
            <Tooltip label="Tạo nhóm chat">
              <ActionIcon
                variant="light"
                size={isMobile ? 40 : 'lg'}
                onClick={onOpenCreateGroup}
                aria-label="Tạo nhóm chat"
              >
                <Users size={16} />
              </ActionIcon>
            </Tooltip>
          </Group>
        </Group>

        <Stack gap="xs">
          <TextInput
            id="conversation-search"
            name="conversationSearch"
            placeholder="Tìm kiếm đoạn chat..."
            size="sm"
            radius="xl"
            leftSection={<Search size={15} />}
            value={search}
            onChange={(event) => setSearch(event.currentTarget.value)}
          />

          <SegmentedControl
            size="xs"
            value={filter}
            onChange={(value) => setFilter(value as ConversationFilter)}
            data={[
              { label: 'Tất cả', value: 'all' },
              { label: 'Chưa đọc', value: 'unread' },
              { label: 'Nhóm', value: 'group' },
            ]}
          />
        </Stack>
      </Box>

      <ScrollArea flex={1} px={8} pb={8}>
        {isLoading ? (
          <Stack gap="xs" p={4}>
            {Array.from({ length: 6 }).map((_, idx) => (
              <Group key={idx} gap="sm" p={6}>
                <Skeleton height={42} circle />
                <Box flex={1}>
                  <Skeleton height={13} width="65%" mb={6} />
                  <Skeleton height={10} width="85%" />
                </Box>
              </Group>
            ))}
          </Stack>
        ) : (
          <Stack gap={2}>
            {aiBot && !existingAiConv && filter === 'all' && !debouncedSearch.trim() && (
              <UnstyledButton
                className={classes.convItem}
                onClick={async () => {
                  const conv = await openAiBotMutation.mutateAsync();
                  onSelectConversation(conv.id);
                }}
              >
                <Group gap="sm" wrap="nowrap">
                  <UserAvatar
                    src={aiBot.avatarUrl}
                    name={aiBot.fullName}
                    size={42}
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
                      Nhấn để trò chuyện với trợ lý AI
                    </Text>
                  </Box>
                </Group>
              </UnstyledButton>
            )}

            {visibleConversations.length === 0 && (existingAiConv || !aiBot) ? (
              <Text size="xs" c="dimmed" ta="center" py="xl">
                {conversations.length === 0
                  ? 'Chưa có cuộc trò chuyện nào'
                  : 'Không tìm thấy đoạn chat phù hợp'}
              </Text>
            ) : (
              visibleConversations.map((conv) => {
                const isActive = conv.id === activeConversationId;
                const counterpart =
                  conv.type === 'Direct'
                    ? conv.participants.find((p) => p.userId !== currentUserId)
                    : null;
                const isAiConv = Boolean(conv.isBot || counterpart?.isBot);
                const isOnline =
                  isAiConv ||
                  (counterpart && !conv.isBlocked
                    ? onlineUserIds.has(counterpart.userId) || conv.isOnline
                    : false);
                const isTypingInConv = (typingUsers[conv.id]?.length ?? 0) > 0;

                return (
                  <UnstyledButton
                    key={conv.id}
                    className={`${classes.convItem} ${isActive ? classes.convItemActive : ''}`}
                    onClick={() => {
                      dismissConversationNotice(conv.id);
                      onSelectConversation(conv.id);
                    }}
                  >
                    <Group gap="sm" wrap="nowrap">
                      <UserAvatar
                        src={conv.displayAvatar}
                        name={conv.displayName}
                        size={42}
                        showStatus={conv.type === 'Direct' && !conv.isBlocked}
                        isOnline={isOnline}
                      />
                      <Box flex={1} style={{ minWidth: 0 }}>
                        <Group justify="space-between" gap="xs" wrap="nowrap">
                          <Group gap={6} wrap="nowrap" style={{ minWidth: 0 }}>
                            <Text size="sm" fw={conv.unreadCount > 0 ? 700 : 600} truncate>
                              {conv.displayName}
                            </Text>
                            {isAiConv && (
                              <Badge
                                size="xs"
                                variant="light"
                                color="violet"
                                leftSection={<Sparkles size={10} />}
                                style={{ flexShrink: 0 }}
                              >
                                AI
                              </Badge>
                            )}
                          </Group>
                          <Text size="xs" c="dimmed" style={{ flexShrink: 0 }}>
                            {formatRelativeTime(conv.updatedAt)}
                          </Text>
                        </Group>
                        <Group justify="space-between" gap="xs" wrap="nowrap" mt={2}>
                          <Text
                            size="xs"
                            c={isTypingInConv ? 'blue' : conv.unreadCount > 0 ? undefined : 'dimmed'}
                            fw={isTypingInConv || conv.unreadCount > 0 ? 600 : 400}
                            fs={isTypingInConv ? 'italic' : undefined}
                            truncate
                          >
                            {isTypingInConv
                              ? 'Đang nhập...'
                              : formatLastMessagePreview(conv.lastMessage, currentUserId)}
                          </Text>
                          {conv.unreadCount > 0 && (
                            <Badge size="xs" circle color="blue" variant="filled">
                              {conv.unreadCount > 99 ? '99+' : conv.unreadCount}
                            </Badge>
                          )}
                        </Group>
                      </Box>
                    </Group>
                  </UnstyledButton>
                );
              })
            )}
          </Stack>
        )}
      </ScrollArea>
    </Box>
  );
}

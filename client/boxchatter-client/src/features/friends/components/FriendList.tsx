import { useState } from 'react';
import {
  ActionIcon,
  Badge,
  Box,
  Card,
  Group,
  Menu,
  SimpleGrid,
  Skeleton,
  Stack,
  Text,
  TextInput,
} from '@mantine/core';
import { useDebouncedValue } from '@mantine/hooks';
import { Ban, MessageCircle, MoreHorizontal, Search, User, UserMinus, Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { ConfirmModal } from '@/components/ui/ConfirmModal';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useOpenDirectChat } from '@/features/chat/hooks/useChat';
import { useBlockUser, useFriends, useUnfriend } from '@/features/friends/hooks/useFriends';
import { useIsMobile } from '@/hooks/useResponsive';
import { useChatStore } from '@/stores/useChatStore';
import type { FriendItem } from '@/types/friend';

export function FriendList() {
  const [search, setSearch] = useState('');
  const [debouncedSearch] = useDebouncedValue(search, 250);
  const [confirmTarget, setConfirmTarget] = useState<{
    action: 'unfriend' | 'block';
    friend: FriendItem;
  } | null>(null);

  const { data: friends = [], isLoading } = useFriends(debouncedSearch.trim() || undefined);
  const unfriendMutation = useUnfriend();
  const blockMutation = useBlockUser();
  const openDirectMutation = useOpenDirectChat();
  const openWindow = useChatStore((state) => state.openWindow);
  const isMobile = useIsMobile();
  const navigate = useNavigate();

  const handleOpenChat = async (friendId: string) => {
    const conv = await openDirectMutation.mutateAsync(friendId);
    if (isMobile) {
      navigate(`/messages?conv=${conv.id}`);
    } else {
      openWindow(conv.id);
    }
  };

  const handleConfirm = () => {
    if (!confirmTarget) {
      return;
    }

    if (confirmTarget.action === 'unfriend') {
      unfriendMutation.mutate(confirmTarget.friend.id, {
        onSuccess: () => setConfirmTarget(null),
      });
    } else {
      blockMutation.mutate(confirmTarget.friend.id, {
        onSuccess: () => setConfirmTarget(null),
      });
    }
  };

  return (
    <Stack gap="md">
      <TextInput
        id="friend-list-search"
        name="friendListSearch"
        placeholder="Tìm kiếm trong danh sách bạn bè..."
        leftSection={<Search size={15} />}
        value={search}
        onChange={(event) => setSearch(event.currentTarget.value)}
        maw={360}
      />

      {isLoading ? (
        <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
          {Array.from({ length: 4 }).map((_, idx) => (
            <Card key={idx} p="md">
              <Group gap="sm">
                <Skeleton height={48} circle />
                <Box flex={1}>
                  <Skeleton height={14} width="60%" mb={6} />
                  <Skeleton height={10} width="40%" />
                </Box>
              </Group>
            </Card>
          ))}
        </SimpleGrid>
      ) : friends.length === 0 ? (
        <EmptyState
          icon={<Users size={24} />}
          title={debouncedSearch.trim() ? 'Không tìm thấy bạn bè' : 'Danh sách bạn bè trống'}
          description={
            debouncedSearch.trim()
              ? 'Thử nhập tên hoặc username khác.'
              : 'Hãy gửi lời mời kết bạn hoặc xem tab Gợi ý kết bạn để mở rộng kết nối.'
          }
        />
      ) : (
        <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
          {friends.map((friend) => (
            <Card key={friend.id} p="md">
              <Group justify="space-between" wrap="nowrap">
                <Group
                  gap="sm"
                  wrap="nowrap"
                  style={{ minWidth: 0, cursor: 'pointer' }}
                  onClick={() => navigate(`/profile/${friend.id}`)}
                >
                  <UserAvatar
                    src={friend.avatarUrl}
                    name={friend.fullName}
                    size={52}
                    showStatus
                    isOnline={friend.isOnline}
                  />
                  <Box style={{ minWidth: 0 }}>
                    <Group gap={6} wrap="nowrap">
                      <Text size="sm" fw={600} truncate>
                        {friend.fullName}
                      </Text>
                      {friend.isOnline && (
                        <Badge size="xs" variant="dot" color="green">
                          Online
                        </Badge>
                      )}
                    </Group>
                    <Text size="xs" c="dimmed" truncate>
                      @{friend.username}
                      {friend.mutualFriendsCount > 0 ? ` · ${friend.mutualFriendsCount} bạn chung` : ''}
                    </Text>
                  </Box>
                </Group>

                <Menu position="bottom-end">
                  <Menu.Target>
                    <ActionIcon
                      variant="subtle"
                      color="gray"
                      size={isMobile ? 40 : 'lg'}
                      style={{ flexShrink: 0 }}
                      aria-label="Tùy chọn bạn bè"
                    >
                      <MoreHorizontal size={18} />
                    </ActionIcon>
                  </Menu.Target>
                  <Menu.Dropdown>
                    <Menu.Item
                      leftSection={<User size={15} />}
                      onClick={() => navigate(`/profile/${friend.id}`)}
                    >
                      Xem trang cá nhân
                    </Menu.Item>
                    <Menu.Item
                      leftSection={<MessageCircle size={15} />}
                      onClick={() => void handleOpenChat(friend.id)}
                    >
                      Nhắn tin
                    </Menu.Item>
                    <Menu.Divider />
                    <Menu.Item
                      color="red"
                      leftSection={<UserMinus size={15} />}
                      onClick={() => setConfirmTarget({ action: 'unfriend', friend })}
                    >
                      Hủy kết bạn
                    </Menu.Item>
                    <Menu.Item
                      color="orange"
                      leftSection={<Ban size={15} />}
                      onClick={() => setConfirmTarget({ action: 'block', friend })}
                    >
                      Chặn người dùng
                    </Menu.Item>
                  </Menu.Dropdown>
                </Menu>
              </Group>
            </Card>
          ))}
        </SimpleGrid>
      )}

      <ConfirmModal
        opened={Boolean(confirmTarget)}
        onClose={() => setConfirmTarget(null)}
        onConfirm={handleConfirm}
        title={confirmTarget?.action === 'unfriend' ? 'Hủy kết bạn' : 'Chặn người dùng'}
        message={
          confirmTarget?.action === 'unfriend'
            ? `Bạn có chắc muốn hủy kết bạn với ${confirmTarget?.friend.fullName}?`
            : `Khi chặn ${confirmTarget?.friend.fullName}, hai bạn sẽ hủy kết bạn và không thể tìm thấy nhau trên BoxChatter.`
        }
        confirmLabel={confirmTarget?.action === 'unfriend' ? 'Hủy kết bạn' : 'Chặn'}
        confirmColor={confirmTarget?.action === 'unfriend' ? 'red' : 'orange'}
        loading={unfriendMutation.isPending || blockMutation.isPending}
      />
    </Stack>
  );
}

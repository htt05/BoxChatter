import { useState } from 'react';
import { Box, Button, Card, Group, SimpleGrid, Skeleton, Stack, Text } from '@mantine/core';
import { Sparkles, UserPlus, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import {
  useFriendSuggestions,
  useSendFriendRequest,
} from '@/features/friends/hooks/useFriends';

export function FriendSuggestionList() {
  const [dismissedIds, setDismissedIds] = useState<string[]>([]);
  const { data: suggestions = [], isLoading } = useFriendSuggestions(12);
  const sendRequestMutation = useSendFriendRequest();
  const navigate = useNavigate();

  const visibleSuggestions = suggestions.filter((s) => !dismissedIds.includes(s.id));

  if (isLoading) {
    return (
      <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }} spacing="sm">
        {Array.from({ length: 6 }).map((_, idx) => (
          <Card key={idx} p="md">
            <Stack gap="sm">
              <Skeleton height={56} circle mx="auto" />
              <Skeleton height={14} width="70%" mx="auto" />
              <Skeleton height={32} radius="md" />
            </Stack>
          </Card>
        ))}
      </SimpleGrid>
    );
  }

  if (visibleSuggestions.length === 0) {
    return (
      <EmptyState
        icon={<Sparkles size={24} />}
        title="Không có gợi ý mới"
        description="Hiện tại chưa có gợi ý kết bạn nào phù hợp. Hãy dùng thanh tìm kiếm để tìm bạn bè!"
      />
    );
  }

  return (
    <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }} spacing="sm">
      {visibleSuggestions.map((item) => (
        <Card key={item.id} p="md">
          <Stack gap="sm" align="center" ta="center">
            <UserAvatar
              src={item.avatarUrl}
              name={item.fullName}
              size={64}
              onClick={() => navigate(`/profile/${item.id}`)}
            />
            <Box w="100%">
              <Text
                size="sm"
                fw={600}
                truncate
                style={{ cursor: 'pointer' }}
                onClick={() => navigate(`/profile/${item.id}`)}
              >
                {item.fullName}
              </Text>
              <Text size="xs" c="dimmed" truncate>
                @{item.username}
                {item.mutualFriendsCount > 0 ? ` · ${item.mutualFriendsCount} bạn chung` : ''}
              </Text>
            </Box>

            <Group w="100%" grow gap="xs">
              <Button
                size="xs"
                leftSection={<UserPlus size={14} />}
                loading={sendRequestMutation.isPending && sendRequestMutation.variables === item.id}
                onClick={() => sendRequestMutation.mutate(item.id)}
              >
                Thêm bạn bè
              </Button>
              <Button
                size="xs"
                variant="default"
                leftSection={<X size={14} />}
                onClick={() => setDismissedIds((prev) => [...prev, item.id])}
              >
                Gỡ
              </Button>
            </Group>
          </Stack>
        </Card>
      ))}
    </SimpleGrid>
  );
}

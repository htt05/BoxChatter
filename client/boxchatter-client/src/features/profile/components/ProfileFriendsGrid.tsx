import { Box, Card, Group, SimpleGrid, Skeleton, Text } from '@mantine/core';
import { Users } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useUserFriends } from '@/features/profile/hooks/useProfile';

interface ProfileFriendsGridProps {
  userId: string;
  enabled?: boolean;
}

export function ProfileFriendsGrid({ userId, enabled = true }: ProfileFriendsGridProps) {
  const { data: friends = [], isLoading } = useUserFriends(userId, enabled);
  const navigate = useNavigate();

  if (isLoading) {
    return (
      <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
        {Array.from({ length: 4 }).map((_, index) => (
          <Card key={index} p="md">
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
    );
  }

  if (friends.length === 0) {
    return (
      <EmptyState
        icon={<Users size={24} />}
        title="Chưa có bạn bè"
        description="Danh sách bạn bè sẽ hiển thị tại đây khi kết nối với mọi người."
      />
    );
  }

  return (
    <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
      {friends.map((friend) => (
        <Card
          key={friend.id}
          p="md"
          style={{ cursor: 'pointer' }}
          onClick={() => navigate(`/profile/${friend.id}`)}
        >
          <Group gap="sm" wrap="nowrap">
            <UserAvatar
              src={friend.avatarUrl}
              name={friend.fullName}
              size={52}
              showStatus
              isOnline={friend.isOnline}
            />
            <Box style={{ minWidth: 0 }}>
              <Text size="sm" fw={600} truncate>
                {friend.fullName}
              </Text>
              <Text size="xs" c="dimmed" truncate>
                @{friend.username}
                {friend.mutualFriendsCount > 0 ? ` · ${friend.mutualFriendsCount} bạn chung` : ''}
              </Text>
            </Box>
          </Group>
        </Card>
      ))}
    </SimpleGrid>
  );
}

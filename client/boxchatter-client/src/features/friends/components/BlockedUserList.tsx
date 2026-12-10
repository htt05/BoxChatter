import { Box, Button, Card, Group, SimpleGrid, Skeleton, Text } from '@mantine/core';
import { Ban, ShieldOff } from 'lucide-react';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useBlockedUsers, useUnblockUser } from '@/features/friends/hooks/useFriends';

export function BlockedUserList() {
  const { data: blockedUsers = [], isLoading } = useBlockedUsers();
  const unblockMutation = useUnblockUser();

  if (isLoading) {
    return (
      <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
        {Array.from({ length: 2 }).map((_, idx) => (
          <Card key={idx} p="md">
            <Group gap="sm">
              <Skeleton height={44} circle />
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

  if (blockedUsers.length === 0) {
    return (
      <EmptyState
        icon={<Ban size={24} />}
        title="Danh sách chặn trống"
        description="Bạn chưa chặn người dùng nào."
      />
    );
  }

  return (
    <SimpleGrid cols={{ base: 1, xs: 2, md: 3 }} spacing="sm">
      {blockedUsers.map((user) => (
        <Card key={user.id} p="md">
          <Group justify="space-between" wrap="nowrap">
            <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
              <UserAvatar src={user.avatarUrl} name={user.fullName} size={44} />
              <Box style={{ minWidth: 0 }}>
                <Text size="sm" fw={600} truncate>
                  {user.fullName}
                </Text>
                <Text size="xs" c="dimmed" truncate>
                  @{user.username}
                </Text>
              </Box>
            </Group>

            <Button
              size="xs"
              variant="light"
              color="orange"
              leftSection={<ShieldOff size={14} />}
              loading={unblockMutation.isPending && unblockMutation.variables === user.id}
              onClick={() => unblockMutation.mutate(user.id)}
            >
              Bỏ chặn
            </Button>
          </Group>
        </Card>
      ))}
    </SimpleGrid>
  );
}

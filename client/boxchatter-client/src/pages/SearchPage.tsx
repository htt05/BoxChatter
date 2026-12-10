import { Badge, Box, Button, Card, Group, Skeleton, Stack, Text, Title } from '@mantine/core';
import { Check, Search, UserPlus, X } from 'lucide-react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import {
  useAcceptFriendRequest,
  useCancelFriendRequest,
  useSendFriendRequest,
} from '@/features/friends/hooks/useFriends';
import { useUserSearch } from '@/features/profile/hooks/useProfile';

export function SearchPage() {
  const [searchParams] = useSearchParams();
  const query = searchParams.get('q') ?? '';
  const navigate = useNavigate();

  const { data: results = [], isLoading } = useUserSearch(query, 50);
  const sendRequest = useSendFriendRequest();
  const cancelRequest = useCancelFriendRequest();
  const acceptRequest = useAcceptFriendRequest();

  return (
    <Stack gap="md">
      <Card p={{ base: 'sm', sm: 'lg' }}>
        <Group justify="space-between">
          <div>
            <Title order={3}>Kết quả tìm kiếm</Title>
            <Text size="sm" c="dimmed">
              {query.trim().length >= 2
                ? `Từ khóa: "${query.trim()}" (${results.length} kết quả)`
                : 'Nhập ít nhất 2 ký tự vào thanh tìm kiếm phía trên'}
            </Text>
          </div>
        </Group>
      </Card>

      {query.trim().length < 2 ? (
        <EmptyState
          icon={<Search size={24} />}
          title="Tìm kiếm mọi người"
          description="Nhập tên hiển thị hoặc username (tối thiểu 2 ký tự) để tìm bạn bè trên BoxChatter."
        />
      ) : isLoading ? (
        <Stack gap="sm">
          {Array.from({ length: 4 }).map((_, idx) => (
            <Card key={idx} p="md">
              <Group gap="sm">
                <Skeleton height={48} circle />
                <Box flex={1}>
                  <Skeleton height={14} width="45%" mb={6} />
                  <Skeleton height={10} width="30%" />
                </Box>
              </Group>
            </Card>
          ))}
        </Stack>
      ) : results.length === 0 ? (
        <EmptyState
          icon={<Search size={24} />}
          title="Không tìm thấy người dùng"
          description={`Không có tài khoản nào khớp với "${query.trim()}".`}
        />
      ) : (
        <Stack gap="sm">
          {results.map((item) => (
            <Card key={item.id} p={{ base: 'sm', sm: 'md' }}>
              <Group justify="space-between" wrap="wrap" gap="sm">
                <Group
                  gap="sm"
                  wrap="nowrap"
                  flex={1}
                  style={{ minWidth: 0, cursor: 'pointer' }}
                  onClick={() => navigate(`/profile/${item.id}`)}
                >
                  <UserAvatar
                    src={item.avatarUrl}
                    name={item.fullName}
                    size={52}
                    showStatus
                    isOnline={item.isOnline}
                  />
                  <Box style={{ minWidth: 0 }}>
                    <Text size="sm" fw={600} truncate>
                      {item.fullName}
                    </Text>
                    <Text size="xs" c="dimmed" truncate>
                      @{item.username}
                      {item.mutualFriendsCount > 0 ? ` · ${item.mutualFriendsCount} bạn chung` : ''}
                    </Text>
                    {item.bio && (
                      <Text size="xs" c="dimmed" lineClamp={1} mt={2}>
                        {item.bio}
                      </Text>
                    )}
                  </Box>
                </Group>

                <Group gap="xs">
                  {item.relationshipStatus === 'Friends' && (
                    <Badge size="md" variant="light" color="green">
                      Bạn bè
                    </Badge>
                  )}

                  {item.relationshipStatus === 'None' && (
                    <Button
                      size="xs"
                      leftSection={<UserPlus size={14} />}
                      loading={sendRequest.isPending && sendRequest.variables === item.id}
                      onClick={() => sendRequest.mutate(item.id)}
                    >
                      Thêm bạn bè
                    </Button>
                  )}

                  {item.relationshipStatus === 'PendingSent' && (
                    <Button
                      size="xs"
                      variant="default"
                      leftSection={<X size={14} />}
                      loading={cancelRequest.isPending && cancelRequest.variables === item.id}
                      onClick={() => cancelRequest.mutate(item.id)}
                    >
                      Hủy lời mời
                    </Button>
                  )}

                  {item.relationshipStatus === 'PendingReceived' && item.friendshipId && (
                    <Button
                      size="xs"
                      leftSection={<Check size={14} />}
                      loading={
                        acceptRequest.isPending &&
                        acceptRequest.variables?.requestId === item.friendshipId
                      }
                      onClick={() =>
                        acceptRequest.mutate({
                          requestId: item.friendshipId!,
                          userId: item.id,
                        })
                      }
                    >
                      Chấp nhận
                    </Button>
                  )}
                </Group>
              </Group>
            </Card>
          ))}
        </Stack>
      )}
    </Stack>
  );
}

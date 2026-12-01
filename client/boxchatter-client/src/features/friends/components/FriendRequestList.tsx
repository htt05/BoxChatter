import { useState } from 'react';
import { Box, Button, Card, Group, SegmentedControl, SimpleGrid, Skeleton, Stack, Text } from '@mantine/core';
import { Check, Inbox, Send, X } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { UserAvatar } from '@/components/ui/UserAvatar';
import {
  useAcceptFriendRequest,
  useCancelFriendRequest,
  useDeclineFriendRequest,
  useFriendRequests,
} from '@/features/friends/hooks/useFriends';
import type { FriendRequestType } from '@/types/friend';

export function FriendRequestList() {
  const [requestType, setRequestType] = useState<FriendRequestType>('received');
  const { data: requests = [], isLoading } = useFriendRequests(requestType);
  const acceptMutation = useAcceptFriendRequest();
  const declineMutation = useDeclineFriendRequest();
  const cancelMutation = useCancelFriendRequest();
  const navigate = useNavigate();

  return (
    <Stack gap="md">
      <Group justify="space-between" wrap="wrap">
        <Text size="sm" c="dimmed">
          {requestType === 'received'
            ? 'Những người đã gửi lời mời kết bạn cho bạn'
            : 'Các lời mời kết bạn bạn đã gửi đi'}
        </Text>

        <SegmentedControl
          value={requestType}
          onChange={(value) => setRequestType(value as FriendRequestType)}
          data={[
            {
              value: 'received',
              label: (
                <Group gap={6} wrap="nowrap">
                  <Inbox size={14} />
                  <span>Đã nhận</span>
                </Group>
              ),
            },
            {
              value: 'sent',
              label: (
                <Group gap={6} wrap="nowrap">
                  <Send size={14} />
                  <span>Đã gửi</span>
                </Group>
              ),
            },
          ]}
        />
      </Group>

      {isLoading ? (
        <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }} spacing="sm">
          {Array.from({ length: 3 }).map((_, idx) => (
            <Card key={idx} p="md">
              <Stack gap="sm">
                <Skeleton height={56} circle mx="auto" />
                <Skeleton height={14} width="70%" mx="auto" />
                <Skeleton height={32} radius="md" />
              </Stack>
            </Card>
          ))}
        </SimpleGrid>
      ) : requests.length === 0 ? (
        <EmptyState
          icon={requestType === 'received' ? <Inbox size={24} /> : <Send size={24} />}
          title={requestType === 'received' ? 'Không có lời mời nào' : 'Chưa gửi lời mời nào'}
          description={
            requestType === 'received'
              ? 'Khi có người gửi lời mời kết bạn, lời mời sẽ hiển thị tại đây.'
              : 'Các lời mời kết bạn đang chờ phản hồi sẽ hiển thị ở mục này.'
          }
        />
      ) : (
        <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }} spacing="sm">
          {requests.map((req) => (
            <Card key={req.requestId} p="md">
              <Stack gap="sm" align="center" ta="center">
                <UserAvatar
                  src={req.avatarUrl}
                  name={req.fullName}
                  size={64}
                  onClick={() => navigate(`/profile/${req.userId}`)}
                />
                <Box w="100%">
                  <Text
                    size="sm"
                    fw={600}
                    truncate
                    style={{ cursor: 'pointer' }}
                    onClick={() => navigate(`/profile/${req.userId}`)}
                  >
                    {req.fullName}
                  </Text>
                  <Text size="xs" c="dimmed" truncate>
                    @{req.username}
                    {req.mutualFriendsCount > 0 ? ` · ${req.mutualFriendsCount} bạn chung` : ''}
                  </Text>
                </Box>

                {requestType === 'received' ? (
                  <Group w="100%" grow gap="xs">
                    <Button
                      size="xs"
                      leftSection={<Check size={14} />}
                      loading={
                        acceptMutation.isPending &&
                        acceptMutation.variables?.requestId === req.requestId
                      }
                      onClick={() =>
                        acceptMutation.mutate({
                          requestId: req.requestId,
                          userId: req.userId,
                        })
                      }
                    >
                      Chấp nhận
                    </Button>
                    <Button
                      size="xs"
                      variant="default"
                      leftSection={<X size={14} />}
                      loading={
                        declineMutation.isPending &&
                        declineMutation.variables?.requestId === req.requestId
                      }
                      onClick={() =>
                        declineMutation.mutate({
                          requestId: req.requestId,
                          userId: req.userId,
                        })
                      }
                    >
                      Từ chối
                    </Button>
                  </Group>
                ) : (
                  <Button
                    fullWidth
                    size="xs"
                    variant="default"
                    leftSection={<X size={14} />}
                    loading={cancelMutation.isPending && cancelMutation.variables === req.userId}
                    onClick={() => cancelMutation.mutate(req.userId)}
                  >
                    Hủy lời mời
                  </Button>
                )}
              </Stack>
            </Card>
          ))}
        </SimpleGrid>
      )}
    </Stack>
  );
}

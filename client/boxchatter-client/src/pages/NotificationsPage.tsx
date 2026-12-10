import { useEffect, useState } from 'react';
import {
  Badge,
  Box,
  Button,
  Card,
  Group,
  Loader,
  SegmentedControl,
  Skeleton,
  Stack,
  Text,
  Title,
} from '@mantine/core';
import { useIntersection } from '@mantine/hooks';
import { Bell, CheckCheck } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { EmptyState } from '@/components/ui/EmptyState';
import { NotificationItemRow } from '@/features/notifications/components/NotificationItemRow';
import {
  type NotificationFilter,
  useInfiniteNotifications,
  useMarkAllNotificationsAsRead,
  useMarkNotificationAsRead,
  useUnreadNotificationCount,
} from '@/features/notifications/hooks/useNotifications';
import {
  getNotificationTargetUrl,
  isRecentNotification,
} from '@/features/notifications/utils/notificationHelpers';
import type { NotificationItem } from '@/types/notification';

export function NotificationsPage() {
  const navigate = useNavigate();
  const [filter, setFilter] = useState<NotificationFilter>('all');

  const { data: unreadCountData } = useUnreadNotificationCount();
  const unreadCount = unreadCountData?.unreadCount ?? 0;

  const notificationsQuery = useInfiniteNotifications(filter, true);
  const markAsReadMutation = useMarkNotificationAsRead();
  const markAllMutation = useMarkAllNotificationsAsRead();

  const { ref: loadMoreRef, entry } = useIntersection({ threshold: 0.2 });

  const items = notificationsQuery.data?.pages.flatMap((page) => page.items) ?? [];
  const recentItems = items.filter((item) => isRecentNotification(item.createdAt));
  const earlierItems = items.filter((item) => !isRecentNotification(item.createdAt));

  useEffect(() => {
    if (
      entry?.isIntersecting &&
      notificationsQuery.hasNextPage &&
      !notificationsQuery.isFetchingNextPage
    ) {
      void notificationsQuery.fetchNextPage();
    }
  }, [entry?.isIntersecting, notificationsQuery]);

  const handleItemClick = (item: NotificationItem) => {
    if (!item.isRead) {
      markAsReadMutation.mutate(item.id);
    }
    navigate(getNotificationTargetUrl(item));
  };

  return (
    <Stack gap="md" maw={720} mx="auto">
      <Card p={{ base: 'sm', sm: 'lg' }}>
        <Stack gap="md">
          <Group justify="space-between" align="center" wrap="wrap" gap="sm">
            <Group gap="xs">
              <Title order={3}>Thông báo</Title>
              {unreadCount > 0 && (
                <Badge size="sm" color="red" variant="filled">
                  {unreadCount} chưa đọc
                </Badge>
              )}
            </Group>

            <Button
              variant="light"
              size="xs"
              leftSection={<CheckCheck size={15} />}
              disabled={unreadCount === 0}
              loading={markAllMutation.isPending}
              onClick={() => markAllMutation.mutate()}
            >
              Đánh dấu tất cả đã đọc
            </Button>
          </Group>

          <SegmentedControl
            w={{ base: '100%', xs: 260 }}
            value={filter}
            onChange={(value) => setFilter(value as NotificationFilter)}
            data={[
              { label: 'Tất cả', value: 'all' },
              { label: 'Chưa đọc', value: 'unread' },
            ]}
          />

          {notificationsQuery.isLoading ? (
            <Stack gap="sm">
              {Array.from({ length: 5 }).map((_, idx) => (
                <Group key={idx} gap="sm" wrap="nowrap" p="xs">
                  <Skeleton height={44} circle />
                  <Box flex={1}>
                    <Skeleton height={13} width="75%" mb={6} />
                    <Skeleton height={11} width="35%" />
                  </Box>
                </Group>
              ))}
            </Stack>
          ) : items.length === 0 ? (
            <EmptyState
              icon={<Bell size={26} />}
              title={
                filter === 'unread'
                  ? 'Không còn thông báo chưa đọc!'
                  : 'Chưa có thông báo nào'
              }
              description="Mọi lượt thích, bình luận, trả lời và lời mời kết bạn mới sẽ xuất hiện tại đây."
            />
          ) : (
            <Stack gap="xs">
              {recentItems.length > 0 && (
                <Stack gap={4}>
                  <Text size="xs" fw={700} c="dimmed" tt="uppercase" px={6}>
                    Mới nhất
                  </Text>
                  {recentItems.map((item) => (
                    <NotificationItemRow
                      key={item.id}
                      notification={item}
                      avatarSize={44}
                      onClick={handleItemClick}
                    />
                  ))}
                </Stack>
              )}

              {earlierItems.length > 0 && (
                <Stack gap={4} mt={recentItems.length > 0 ? 'xs' : 0}>
                  <Text size="xs" fw={700} c="dimmed" tt="uppercase" px={6}>
                    Trước đó
                  </Text>
                  {earlierItems.map((item) => (
                    <NotificationItemRow
                      key={item.id}
                      notification={item}
                      avatarSize={44}
                      onClick={handleItemClick}
                    />
                  ))}
                </Stack>
              )}

              <Box ref={loadMoreRef} h={1} />

              {notificationsQuery.isFetchingNextPage && (
                <Group justify="center" py="sm">
                  <Loader size="sm" />
                </Group>
              )}
            </Stack>
          )}
        </Stack>
      </Card>
    </Stack>
  );
}

import type { RefObject } from 'react';
import {
  Box,
  Button,
  Divider,
  Group,
  Loader,
  ScrollArea,
  SegmentedControl,
  Skeleton,
  Stack,
  Text,
  UnstyledButton,
} from '@mantine/core';
import { Bell, CheckCheck } from 'lucide-react';
import { NotificationItemRow } from '@/features/notifications/components/NotificationItemRow';
import type { NotificationFilter } from '@/features/notifications/hooks/useNotifications';
import type { NotificationItem } from '@/types/notification';

interface NotificationDropdownContentProps {
  unreadCount: number;
  filter: NotificationFilter;
  onFilterChange: (filter: NotificationFilter) => void;
  items: NotificationItem[];
  isLoading: boolean;
  isFetchingNextPage: boolean;
  isMarkAllPending: boolean;
  onMarkAllRead: () => void;
  onItemClick: (item: NotificationItem) => void;
  onViewAll: () => void;
  loadMoreRef: (node?: Element | null) => void;
  scrollMaxHeight?: number | string;
  scrollRef?: RefObject<HTMLDivElement | null>;
}

export function NotificationDropdownContent({
  unreadCount,
  filter,
  onFilterChange,
  items,
  isLoading,
  isFetchingNextPage,
  isMarkAllPending,
  onMarkAllRead,
  onItemClick,
  onViewAll,
  loadMoreRef,
  scrollMaxHeight = 380,
}: NotificationDropdownContentProps) {
  return (
    <Stack gap={0}>
      <Box p="sm" pb="xs">
        <Group justify="space-between" align="center" mb="xs" wrap="wrap" gap="xs">
          <Group gap={6}>
            <Text size="sm" fw={700}>
              Thông báo
            </Text>
            {unreadCount > 0 && (
              <Text size="xs" fw={600} c="blue">
                ({unreadCount} chưa đọc)
              </Text>
            )}
          </Group>

          {unreadCount > 0 && (
            <UnstyledButton onClick={onMarkAllRead} disabled={isMarkAllPending}>
              <Group gap={4}>
                <CheckCheck size={14} color="var(--mantine-color-blue-filled)" />
                <Text size="xs" fw={600} c="blue">
                  Đánh dấu tất cả đã đọc
                </Text>
              </Group>
            </UnstyledButton>
          )}
        </Group>

        <SegmentedControl
          fullWidth
          size="xs"
          value={filter}
          onChange={(val) => onFilterChange(val as NotificationFilter)}
          data={[
            { label: 'Tất cả', value: 'all' },
            { label: 'Chưa đọc', value: 'unread' },
          ]}
        />
      </Box>

      <Divider />

      <ScrollArea.Autosize mah={scrollMaxHeight} p={6}>
        {isLoading ? (
          <Stack gap="xs" p={6}>
            {Array.from({ length: 4 }).map((_, idx) => (
              <Group key={idx} gap="sm" wrap="nowrap">
                <Skeleton height={38} circle />
                <Box flex={1}>
                  <Skeleton height={12} width="85%" mb={6} />
                  <Skeleton height={10} width="40%" />
                </Box>
              </Group>
            ))}
          </Stack>
        ) : items.length === 0 ? (
          <Stack align="center" gap={4} py="xl" px="md">
            <Bell size={24} color="var(--mantine-color-dimmed)" />
            <Text size="sm" fw={600} ta="center">
              {filter === 'unread' ? 'Bạn đã đọc hết thông báo!' : 'Chưa có thông báo nào'}
            </Text>
            <Text size="xs" c="dimmed" ta="center">
              Thông báo tương tác mới sẽ hiển thị tại đây.
            </Text>
          </Stack>
        ) : (
          <Stack gap={2}>
            {items.map((item) => (
              <NotificationItemRow
                key={item.id}
                notification={item}
                onClick={onItemClick}
              />
            ))}

            <Box ref={loadMoreRef} h={1} />

            {isFetchingNextPage && (
              <Group justify="center" py="xs">
                <Loader size="xs" />
              </Group>
            )}
          </Stack>
        )}
      </ScrollArea.Autosize>

      <Divider />

      <Box p={8}>
        <Button variant="light" size="xs" fullWidth onClick={onViewAll}>
          Xem tất cả thông báo
        </Button>
      </Box>
    </Stack>
  );
}

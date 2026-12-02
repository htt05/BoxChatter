import { useEffect, useRef, useState } from 'react';
import {
  ActionIcon,
  Box,
  Button,
  Divider,
  Group,
  Indicator,
  Loader,
  Popover,
  ScrollArea,
  SegmentedControl,
  Skeleton,
  Stack,
  Text,
  Tooltip,
  UnstyledButton,
} from '@mantine/core';
import { useIntersection, useMediaQuery } from '@mantine/hooks';
import { Bell, CheckCheck } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import classes from '@/features/notifications/components/NotificationBell.module.css';
import { NotificationItemRow } from '@/features/notifications/components/NotificationItemRow';
import {
  type NotificationFilter,
  useInfiniteNotifications,
  useMarkAllNotificationsAsRead,
  useMarkNotificationAsRead,
  useUnreadNotificationCount,
} from '@/features/notifications/hooks/useNotifications';
import { getNotificationTargetUrl } from '@/features/notifications/utils/notificationHelpers';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { NotificationItem } from '@/types/notification';

export function NotificationBell() {
  const navigate = useNavigate();
  const [opened, setOpened] = useState(false);
  const [filter, setFilter] = useState<NotificationFilter>('all');
  const hoverTimerRef = useRef<number | null>(null);
  const openSourceRef = useRef<'hover' | 'click' | null>(null);
  const canHover = useMediaQuery('(hover: hover) and (pointer: fine)') ?? false;
  const setBellPopoverOpen = useNotificationStore((state) => state.setBellPopoverOpen);

  const closePopover = () => {
    if (hoverTimerRef.current !== null) {
      window.clearTimeout(hoverTimerRef.current);
      hoverTimerRef.current = null;
    }
    openSourceRef.current = null;
    setOpened(false);
  };

  const { data: unreadCountData } = useUnreadNotificationCount();
  const unreadCount = unreadCountData?.unreadCount ?? 0;

  const notificationsQuery = useInfiniteNotifications(filter, opened);
  const markAsReadMutation = useMarkNotificationAsRead();
  const markAllMutation = useMarkAllNotificationsAsRead();

  const { ref: loadMoreRef, entry } = useIntersection({ threshold: 0.2 });

  const items = notificationsQuery.data?.pages.flatMap((page) => page.items) ?? [];

  useEffect(() => {
    setBellPopoverOpen(opened);
    return () => {
      setBellPopoverOpen(false);
    };
  }, [opened, setBellPopoverOpen]);

  useEffect(() => {
    if (
      opened &&
      entry?.isIntersecting &&
      notificationsQuery.hasNextPage &&
      !notificationsQuery.isFetchingNextPage
    ) {
      void notificationsQuery.fetchNextPage();
    }
  }, [
    opened,
    entry?.isIntersecting,
    notificationsQuery,
  ]);

  useEffect(() => {
    return () => {
      if (hoverTimerRef.current !== null) {
        window.clearTimeout(hoverTimerRef.current);
      }
    };
  }, []);

  const clearHoverTimer = () => {
    if (hoverTimerRef.current !== null) {
      window.clearTimeout(hoverTimerRef.current);
      hoverTimerRef.current = null;
    }
  };

  const handleMouseEnter = () => {
    if (!canHover) {
      return;
    }
    clearHoverTimer();
    if (!opened) {
      openSourceRef.current = 'hover';
      setOpened(true);
    }
  };

  const handleMouseLeave = () => {
    if (!canHover || openSourceRef.current !== 'hover') {
      return;
    }
    clearHoverTimer();
    hoverTimerRef.current = window.setTimeout(() => {
      openSourceRef.current = null;
      setOpened(false);
    }, 180);
  };

  const handleBellClick = () => {
    clearHoverTimer();
    if (!opened) {
      openSourceRef.current = 'click';
      setOpened(true);
      return;
    }
    if (openSourceRef.current === 'hover') {
      openSourceRef.current = 'click';
      return;
    }
    openSourceRef.current = null;
    setOpened(false);
  };

  const handleNotificationClick = (item: NotificationItem) => {
    if (!item.isRead) {
      markAsReadMutation.mutate(item.id);
    }
    closePopover();
    navigate(getNotificationTargetUrl(item));
  };

  return (
    <Box
      className={classes.bellWrapper}
      onMouseEnter={handleMouseEnter}
      onMouseLeave={handleMouseLeave}
    >
      <Popover
        opened={opened}
        onChange={(nextOpened) => {
          if (nextOpened) {
            setOpened(true);
          } else {
            closePopover();
          }
        }}
        position="bottom-end"
        floatingStrategy="fixed"
        shadow="md"
        width={360}
        offset={8}
      >
        <Popover.Target>
          <Tooltip label="Thông báo" disabled={opened}>
            <Indicator
              disabled={unreadCount === 0}
              label={unreadCount > 9 ? '9+' : unreadCount}
              size={16}
              color="red"
            >
              <ActionIcon
                variant={opened ? 'light' : 'default'}
                color={opened ? 'blue' : undefined}
                size="lg"
                onClick={handleBellClick}
                aria-label="Thông báo"
              >
                <Bell size={18} />
              </ActionIcon>
            </Indicator>
          </Tooltip>
        </Popover.Target>

        <Popover.Dropdown p={0} className={classes.popoverDropdown}>
          <Stack gap={0}>
            <Box p="sm" pb="xs">
              <Group justify="space-between" align="center" mb="xs">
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
                  <UnstyledButton
                    onClick={() => markAllMutation.mutate()}
                    disabled={markAllMutation.isPending}
                  >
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
                onChange={(val) => setFilter(val as NotificationFilter)}
                data={[
                  { label: 'Tất cả', value: 'all' },
                  { label: 'Chưa đọc', value: 'unread' },
                ]}
              />
            </Box>

            <Divider />

            <ScrollArea.Autosize mah={380} p={6}>
              {notificationsQuery.isLoading ? (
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
                    {filter === 'unread'
                      ? 'Bạn đã đọc hết thông báo!'
                      : 'Chưa có thông báo nào'}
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
                      onClick={handleNotificationClick}
                    />
                  ))}

                  <Box ref={loadMoreRef} h={1} />

                  {notificationsQuery.isFetchingNextPage && (
                    <Group justify="center" py="xs">
                      <Loader size="xs" />
                    </Group>
                  )}
                </Stack>
              )}
            </ScrollArea.Autosize>

            <Divider />

            <Box p={8}>
              <Button
                variant="light"
                size="xs"
                fullWidth
                onClick={() => {
                  closePopover();
                  navigate('/notifications');
                }}
              >
                Xem tất cả thông báo
              </Button>
            </Box>
          </Stack>
        </Popover.Dropdown>
      </Popover>
    </Box>
  );
}

import { useEffect, useRef, useState } from 'react';
import { ActionIcon, Box, Drawer, Indicator, Popover, Tooltip } from '@mantine/core';
import { useIntersection, useMediaQuery } from '@mantine/hooks';
import { Bell } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import classes from '@/features/notifications/components/NotificationBell.module.css';
import { NotificationDropdownContent } from '@/features/notifications/components/NotificationDropdownContent';
import {
  type NotificationFilter,
  useInfiniteNotifications,
  useMarkAllNotificationsAsRead,
  useMarkNotificationAsRead,
  useUnreadNotificationCount,
} from '@/features/notifications/hooks/useNotifications';
import { getNotificationTargetUrl } from '@/features/notifications/utils/notificationHelpers';
import { useIsMobile } from '@/hooks/useResponsive';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { NotificationItem } from '@/types/notification';

export function NotificationBell() {
  const navigate = useNavigate();
  const isMobile = useIsMobile();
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
  }, [opened, entry?.isIntersecting, notificationsQuery]);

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
    if (!canHover || isMobile) {
      return;
    }
    clearHoverTimer();
    if (!opened) {
      openSourceRef.current = 'hover';
      setOpened(true);
    }
  };

  const handleMouseLeave = () => {
    if (!canHover || isMobile || openSourceRef.current !== 'hover') {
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

  const bellTrigger = (
    <Tooltip label="Thông báo" disabled={opened || isMobile}>
      <Indicator
        disabled={unreadCount === 0}
        label={unreadCount > 9 ? '9+' : unreadCount}
        size={16}
        color="red"
      >
        <ActionIcon
          variant={opened ? 'light' : 'default'}
          color={opened ? 'blue' : undefined}
          size={isMobile ? 40 : 'lg'}
          onClick={handleBellClick}
          aria-label="Thông báo"
        >
          <Bell size={18} />
        </ActionIcon>
      </Indicator>
    </Tooltip>
  );

  const dropdownContent = (
    <NotificationDropdownContent
      unreadCount={unreadCount}
      filter={filter}
      onFilterChange={setFilter}
      items={items}
      isLoading={notificationsQuery.isLoading}
      isFetchingNextPage={notificationsQuery.isFetchingNextPage}
      isMarkAllPending={markAllMutation.isPending}
      onMarkAllRead={() => markAllMutation.mutate()}
      onItemClick={handleNotificationClick}
      onViewAll={() => {
        closePopover();
        navigate('/notifications');
      }}
      loadMoreRef={loadMoreRef}
      scrollMaxHeight={isMobile ? '55dvh' : 380}
    />
  );

  if (isMobile) {
    return (
      <>
        {bellTrigger}
        <Drawer
          opened={opened}
          onClose={closePopover}
          position="bottom"
          size="85%"
          withCloseButton={false}
          padding={0}
        >
          {dropdownContent}
        </Drawer>
      </>
    );
  }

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
        <Popover.Target>{bellTrigger}</Popover.Target>
        <Popover.Dropdown p={0} className={classes.popoverDropdown}>
          {dropdownContent}
        </Popover.Dropdown>
      </Popover>
    </Box>
  );
}

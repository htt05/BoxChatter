import { AppShell, Badge, Box, Divider, Group, NavLink, Stack, Text, UnstyledButton } from '@mantine/core';
import { Ban, Bell, Home, MessageCircle, UserPlus, Users } from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useConversations } from '@/features/chat/hooks/useChat';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useUnreadNotificationCount } from '@/features/notifications/hooks/useNotifications';
import { useAuthStore } from '@/stores/useAuthStore';

interface NavbarSidebarProps {
  onNavigate?: () => void;
}

export function NavbarContent({ onNavigate }: NavbarSidebarProps) {
  const user = useAuthStore((state) => state.user);
  const navigate = useNavigate();
  const location = useLocation();
  const { data: conversations = [] } = useConversations();
  const { data: unreadNotifData } = useUnreadNotificationCount();
  const totalUnreadCount = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);
  const unreadNotifCount = unreadNotifData?.unreadCount ?? 0;

  const handleGo = (path: string) => {
    navigate(path);
    onNavigate?.();
  };

  const searchParams = new URLSearchParams(location.search);
  const currentTab = searchParams.get('tab');

  const items = [
    {
      label: 'Bảng tin',
      icon: Home,
      path: '/',
      active: location.pathname === '/',
    },
    {
      label: 'Thông báo',
      icon: Bell,
      path: '/notifications',
      active: location.pathname.startsWith('/notifications'),
    },
    {
      label: 'Bạn bè',
      icon: Users,
      path: '/friends?tab=all',
      active: location.pathname === '/friends' && (currentTab === 'all' || currentTab === null),
    },
    {
      label: 'Lời mời kết bạn',
      icon: UserPlus,
      path: '/friends?tab=requests',
      active: location.pathname === '/friends' && currentTab === 'requests',
    },
    {
      label: 'Tin nhắn',
      icon: MessageCircle,
      path: '/messages',
      active: location.pathname.startsWith('/messages'),
    },
    {
      label: 'Danh sách chặn',
      icon: Ban,
      path: '/friends?tab=blocked',
      active: location.pathname === '/friends' && currentTab === 'blocked',
    },
  ];

  return (
    <Stack gap="xs">
      {user && (
        <UnstyledButton
          className={classes.profileCardLink}
          onClick={() => handleGo(`/profile/${user.id}`)}
        >
          <Group gap="sm" wrap="nowrap">
            <UserAvatar src={user.avatarUrl} name={user.fullName} size={40} />
            <Box style={{ minWidth: 0 }}>
              <Text size="sm" fw={600} truncate>
                {user.fullName}
              </Text>
              <Text size="xs" c="dimmed" truncate>
                Xem trang cá nhân
              </Text>
            </Box>
          </Group>
        </UnstyledButton>
      )}

      <Divider />

      <Stack gap={4}>
        {items.map((item) => {
          const Icon = item.icon;
          const badgeCount =
            item.path === '/messages'
              ? totalUnreadCount
              : item.path === '/notifications'
                ? unreadNotifCount
                : 0;
          const badgeColor = item.path === '/notifications' ? 'red' : 'blue';

          return (
            <NavLink
              key={item.path}
              label={item.label}
              leftSection={<Icon size={18} />}
              rightSection={
                badgeCount > 0 ? (
                  <Badge size="xs" circle color={badgeColor} variant="filled">
                    {badgeCount > 99 ? '99+' : badgeCount}
                  </Badge>
                ) : undefined
              }
              active={item.active}
              onClick={() => handleGo(item.path)}
              variant="light"
              style={{ borderRadius: 'var(--mantine-radius-md)' }}
            />
          );
        })}
      </Stack>
    </Stack>
  );
}

export function NavbarSidebar({ onNavigate }: NavbarSidebarProps) {
  return (
    <AppShell.Navbar p="sm">
      <NavbarContent onNavigate={onNavigate} />
    </AppShell.Navbar>
  );
}

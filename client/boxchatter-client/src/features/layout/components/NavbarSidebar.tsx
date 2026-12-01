import { AppShell, Badge, Box, Divider, Group, NavLink, Stack, Text, UnstyledButton } from '@mantine/core';
import { Ban, Home, MessageCircle, UserPlus, Users } from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useConversations } from '@/features/chat/hooks/useChat';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useAuthStore } from '@/stores/useAuthStore';

interface NavbarSidebarProps {
  onNavigate?: () => void;
}

export function NavbarSidebar({ onNavigate }: NavbarSidebarProps) {
  const user = useAuthStore((state) => state.user);
  const navigate = useNavigate();
  const location = useLocation();
  const { data: conversations = [] } = useConversations();
  const totalUnreadCount = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);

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
    <AppShell.Navbar p="sm">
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
            return (
              <NavLink
                key={item.path}
                label={item.label}
                leftSection={<Icon size={18} />}
                rightSection={
                  item.path === '/messages' && totalUnreadCount > 0 ? (
                    <Badge size="xs" circle color="blue" variant="filled">
                      {totalUnreadCount > 99 ? '99+' : totalUnreadCount}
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
    </AppShell.Navbar>
  );
}

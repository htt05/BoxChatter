import { Box, Indicator, Text, UnstyledButton } from '@mantine/core';
import { Bell, Home, MessageCircle, User, Users } from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useConversations } from '@/features/chat/hooks/useChat';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useUnreadNotificationCount } from '@/features/notifications/hooks/useNotifications';
import { useAuthStore } from '@/stores/useAuthStore';

export function MobileBottomNav() {
  const navigate = useNavigate();
  const location = useLocation();
  const user = useAuthStore((state) => state.user);
  const { data: conversations = [] } = useConversations();
  const { data: unreadNotifData } = useUnreadNotificationCount();

  const totalUnreadMessages = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);
  const unreadNotifCount = unreadNotifData?.unreadCount ?? 0;

  const profilePath = user ? `/profile/${user.id}` : '/';

  const tabs = [
    {
      path: '/',
      label: 'Trang chủ',
      icon: Home,
      active: location.pathname === '/',
      badgeCount: 0,
      badgeColor: 'blue' as const,
    },
    {
      path: '/friends',
      label: 'Bạn bè',
      icon: Users,
      active: location.pathname.startsWith('/friends'),
      badgeCount: 0,
      badgeColor: 'blue' as const,
    },
    {
      path: '/messages',
      label: 'Tin nhắn',
      icon: MessageCircle,
      active: location.pathname.startsWith('/messages'),
      badgeCount: totalUnreadMessages,
      badgeColor: 'blue' as const,
    },
    {
      path: '/notifications',
      label: 'Thông báo',
      icon: Bell,
      active: location.pathname.startsWith('/notifications'),
      badgeCount: unreadNotifCount,
      badgeColor: 'red' as const,
    },
    {
      path: profilePath,
      label: 'Cá nhân',
      icon: User,
      active: user ? location.pathname.startsWith(`/profile/${user.id}`) : false,
      badgeCount: 0,
      badgeColor: 'blue' as const,
    },
  ];

  return (
    <Box component="nav" aria-label="Điều hướng chính" className={classes.mobileBottomNav} hiddenFrom="sm">
      <Box className={classes.mobileBottomNavInner}>
        {tabs.map((tab) => {
          const Icon = tab.icon;
          return (
            <UnstyledButton
              key={tab.label}
              onClick={() => navigate(tab.path)}
              aria-label={tab.label}
              className={`${classes.mobileBottomNavItem} ${
                tab.active ? classes.mobileBottomNavItemActive : ''
              }`}
            >
              {tab.badgeCount > 0 ? (
                <Indicator
                  label={tab.badgeCount > 99 ? '99+' : tab.badgeCount}
                  size={15}
                  color={tab.badgeColor}
                >
                  <Icon size={20} />
                </Indicator>
              ) : (
                <Icon size={20} />
              )}
              <Text span className={classes.mobileBottomNavLabel}>
                {tab.label}
              </Text>
            </UnstyledButton>
          );
        })}
      </Box>
    </Box>
  );
}

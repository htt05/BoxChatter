import {
  ActionIcon,
  AppShell,
  Badge,
  Box,
  Burger,
  Group,
  Indicator,
  Menu,
  ScrollArea,
  Stack,
  Text,
  Tooltip,
  UnstyledButton,
  useComputedColorScheme,
  useMantineColorScheme,
} from '@mantine/core';
import { useIsMobile } from '@/hooks/useResponsive';
import {
  Home,
  KeyRound,
  LogOut,
  MessageCircle,
  Moon,
  Sun,
  User,
  Users,
  Volume2,
  VolumeX,
} from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { BrandLogo } from '@/components/ui/BrandLogo';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useLogout } from '@/features/auth/hooks/useAuth';
import { useConversations } from '@/features/chat/hooks/useChat';
import { formatLastMessagePreview } from '@/features/chat/utils/chatHelpers';
import { formatRelativeTime } from '@/features/feed/utils/dateTime';
import { HeaderSearchBar } from '@/features/layout/components/HeaderSearchBar';
import classes from '@/features/layout/components/MainLayout.module.css';
import { NotificationBell } from '@/features/notifications/components/NotificationBell';
import { useNotificationSound } from '@/hooks/useNotificationSound';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';

interface AppHeaderProps {
  mobileNavOpened: boolean;
  onToggleMobileNav: () => void;
  onOpenChangePassword: () => void;
}

const NAV_TABS = [
  { path: '/', label: 'Trang chủ', icon: Home },
  { path: '/friends', label: 'Bạn bè', icon: Users },
  { path: '/messages', label: 'Tin nhắn', icon: MessageCircle },
] as const;

export function AppHeader({
  mobileNavOpened,
  onToggleMobileNav,
  onOpenChangePassword,
}: AppHeaderProps) {
  const { toggleColorScheme } = useMantineColorScheme();
  const computedColorScheme = useComputedColorScheme('light');
  const isMobile = useIsMobile();
  const user = useAuthStore((state) => state.user);
  const logoutMutation = useLogout();
  const navigate = useNavigate();
  const location = useLocation();
  const { data: conversations = [] } = useConversations();
  const openWindow = useChatStore((state) => state.openWindow);
  const setActiveConversation = useChatStore((state) => state.setActiveConversation);
  const { isMuted, toggleMuted } = useNotificationSound();
  const totalUnreadCount = conversations.reduce((sum, conv) => sum + conv.unreadCount, 0);

  return (
    <AppShell.Header px={{ base: 'xs', sm: 'md' }}>
      <Group h="100%" justify="space-between" gap="xs" wrap="nowrap">
        <Group gap="xs" wrap="nowrap" style={{ minWidth: 0 }}>
          <Burger
            opened={mobileNavOpened}
            onClick={onToggleMobileNav}
            hiddenFrom="md"
            size="sm"
            w={isMobile ? 40 : undefined}
            miw={isMobile ? 40 : undefined}
            h={isMobile ? 40 : undefined}
            mih={isMobile ? 40 : undefined}
            style={{ flexShrink: 0 }}
            aria-label="Mở menu điều hướng"
          />
          <UnstyledButton onClick={() => navigate('/')} style={{ flexShrink: 0 }}>
            <BrandLogo size={isMobile ? 'sm' : 'md'} />
          </UnstyledButton>

          {!isMobile && <HeaderSearchBar mode="inline" />}
        </Group>

        <Group gap={4} visibleFrom="sm" wrap="nowrap">
          {NAV_TABS.map(({ path, label, icon: Icon }) => {
            const isActive =
              path === '/' ? location.pathname === '/' : location.pathname.startsWith(path);
            return (
              <Tooltip key={path} label={label}>
                <UnstyledButton
                  onClick={() => navigate(path)}
                  className={`${classes.headerNavBtn} ${isActive ? classes.headerNavBtnActive : ''}`}
                  aria-label={label}
                >
                  {path === '/messages' && totalUnreadCount > 0 ? (
                    <Indicator
                      label={totalUnreadCount > 99 ? '99+' : totalUnreadCount}
                      size={16}
                      color="red"
                    >
                      <Icon size={20} />
                    </Indicator>
                  ) : (
                    <Icon size={20} />
                  )}
                </UnstyledButton>
              </Tooltip>
            );
          })}
        </Group>

        <Group gap={isMobile ? 4 : 'xs'} wrap="nowrap">
          {isMobile && <HeaderSearchBar mode="icon" />}

          <Box visibleFrom="sm">
            <Menu position="bottom-end" width={310}>
            <Menu.Target>
              <Tooltip label="Tin nhắn gần đây">
                <Indicator
                  disabled={totalUnreadCount === 0}
                  label={totalUnreadCount > 99 ? '99+' : totalUnreadCount}
                  size={16}
                  color="red"
                >
                  <ActionIcon variant="default" size="lg" aria-label="Tin nhắn gần đây">
                    <MessageCircle size={18} />
                  </ActionIcon>
                </Indicator>
              </Tooltip>
            </Menu.Target>

            <Menu.Dropdown p="xs">
              <Group justify="space-between" px={6} py={4}>
                <Text size="sm" fw={700}>
                  Tin nhắn
                </Text>
                <UnstyledButton onClick={() => navigate('/messages')}>
                  <Text size="xs" c="blue" fw={600}>
                    Xem tất cả
                  </Text>
                </UnstyledButton>
              </Group>

              <Menu.Divider />

              <ScrollArea mah={280}>
                {conversations.length === 0 ? (
                  <Text size="xs" c="dimmed" ta="center" py="md">
                    Chưa có cuộc trò chuyện nào
                  </Text>
                ) : (
                  <Stack gap={2}>
                    {conversations.slice(0, 8).map((conv) => (
                      <Menu.Item
                        key={conv.id}
                        onClick={() => {
                          if (location.pathname.startsWith('/messages')) {
                            setActiveConversation(conv.id);
                          } else if (isMobile) {
                            navigate(`/messages?conv=${conv.id}`);
                          } else {
                            openWindow(conv.id);
                          }
                        }}
                      >
                        <Group gap="sm" wrap="nowrap">
                          <UserAvatar
                            src={conv.displayAvatar}
                            name={conv.displayName}
                            size={34}
                            showStatus={conv.type === 'Direct' && !conv.isBlocked}
                            isOnline={!conv.isBlocked && conv.isOnline}
                          />
                          <Box flex={1} style={{ minWidth: 0 }}>
                            <Group justify="space-between" gap={4} wrap="nowrap">
                              <Text size="xs" fw={conv.unreadCount > 0 ? 700 : 600} truncate>
                                {conv.displayName}
                              </Text>
                              <Text size="xs" c="dimmed" style={{ flexShrink: 0 }}>
                                {formatRelativeTime(conv.updatedAt)}
                              </Text>
                            </Group>
                            <Group justify="space-between" gap={4} wrap="nowrap">
                              <Text size="xs" c="dimmed" truncate>
                                {formatLastMessagePreview(conv.lastMessage, user?.id)}
                              </Text>
                              {conv.unreadCount > 0 && (
                                <Badge size="xs" circle color="blue">
                                  {conv.unreadCount}
                                </Badge>
                              )}
                            </Group>
                          </Box>
                        </Group>
                      </Menu.Item>
                    ))}
                  </Stack>
                )}
              </ScrollArea>
            </Menu.Dropdown>
          </Menu>
          </Box>

          <Tooltip label={computedColorScheme === 'dark' ? 'Chế độ sáng' : 'Chế độ tối'}>
            <ActionIcon
              variant="default"
              size={isMobile ? 40 : 'lg'}
              onClick={toggleColorScheme}
              aria-label="Chuyển giao diện sáng tối"
            >
              {computedColorScheme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}
            </ActionIcon>
          </Tooltip>

          <NotificationBell />

          {user && (
            <Menu position="bottom-end" width={220}>
              <Menu.Target>
                <UnstyledButton
                  aria-label="Menu tài khoản"
                  w={isMobile ? 40 : undefined}
                  h={isMobile ? 40 : undefined}
                  style={{ display: 'inline-flex', alignItems: 'center', justifyContent: 'center' }}
                >
                  <UserAvatar src={user.avatarUrl} name={user.fullName} size={36} />
                </UnstyledButton>
              </Menu.Target>

              <Menu.Dropdown>
                <Menu.Label>
                  <Text size="sm" fw={600} truncate>
                    {user.fullName}
                  </Text>
                  <Text size="xs" c="dimmed" truncate>
                    @{user.username}
                  </Text>
                </Menu.Label>

                <Menu.Divider />

                <Menu.Item
                  leftSection={<User size={15} />}
                  onClick={() => navigate(`/profile/${user.id}`)}
                >
                  Trang cá nhân
                </Menu.Item>

                <Menu.Item leftSection={<KeyRound size={15} />} onClick={onOpenChangePassword}>
                  Đổi mật khẩu
                </Menu.Item>

                <Menu.Item
                  leftSection={isMuted ? <VolumeX size={15} /> : <Volume2 size={15} />}
                  onClick={toggleMuted}
                >
                  {isMuted ? 'Âm thanh: Đang tắt' : 'Âm thanh: Đang bật'}
                </Menu.Item>

                <Menu.Divider />

                <Menu.Item
                  color="red"
                  leftSection={<LogOut size={15} />}
                  disabled={logoutMutation.isPending}
                  onClick={() => logoutMutation.mutate()}
                >
                  Đăng xuất
                </Menu.Item>
              </Menu.Dropdown>
            </Menu>
          )}
        </Group>
      </Group>
    </AppShell.Header>
  );
}

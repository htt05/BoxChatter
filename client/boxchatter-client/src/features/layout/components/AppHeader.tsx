import {
  ActionIcon,
  AppShell,
  Burger,
  Group,
  Menu,
  Text,
  Tooltip,
  UnstyledButton,
  useComputedColorScheme,
  useMantineColorScheme,
} from '@mantine/core';
import {
  Bell,
  Home,
  KeyRound,
  LogOut,
  MessageCircle,
  Moon,
  Sun,
  User,
  Users,
} from 'lucide-react';
import { useLocation, useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useLogout } from '@/features/auth/hooks/useAuth';
import { HeaderSearchBar } from '@/features/layout/components/HeaderSearchBar';
import classes from '@/features/layout/components/MainLayout.module.css';
import { useAuthStore } from '@/stores/useAuthStore';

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
  const user = useAuthStore((state) => state.user);
  const logoutMutation = useLogout();
  const navigate = useNavigate();
  const location = useLocation();

  return (
    <AppShell.Header px="md">
      <Group h="100%" justify="space-between" wrap="nowrap">
        <Group gap="sm" wrap="nowrap">
          <Burger
            opened={mobileNavOpened}
            onClick={onToggleMobileNav}
            hiddenFrom="lg"
            size="sm"
            aria-label="Mở menu điều hướng"
          />
          <UnstyledButton onClick={() => navigate('/')}>
            <Text fw={800} size="lg" c="blue" style={{ letterSpacing: '-0.4px' }}>
              BOXCHATTER
            </Text>
          </UnstyledButton>

          <HeaderSearchBar />
        </Group>

        <Group gap={6} visibleFrom="md" wrap="nowrap">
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
                  <Icon size={20} />
                </UnstyledButton>
              </Tooltip>
            );
          })}
        </Group>

        <Group gap="xs" wrap="nowrap">
          <Tooltip label={computedColorScheme === 'dark' ? 'Chế độ sáng' : 'Chế độ tối'}>
            <ActionIcon
              variant="default"
              size="lg"
              onClick={toggleColorScheme}
              aria-label="Chuyển giao diện sáng tối"
            >
              {computedColorScheme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}
            </ActionIcon>
          </Tooltip>

          <Tooltip label="Thông báo (sẽ kích hoạt ở Phase 5)">
            <ActionIcon variant="default" size="lg" aria-label="Thông báo">
              <Bell size={18} />
            </ActionIcon>
          </Tooltip>

          {user && (
            <Menu position="bottom-end" width={220}>
              <Menu.Target>
                <UnstyledButton aria-label="Menu tài khoản">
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

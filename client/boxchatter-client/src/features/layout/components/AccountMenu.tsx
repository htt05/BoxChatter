import { useState } from 'react';
import { Menu, Text, UnstyledButton } from '@mantine/core';
import { notifications } from '@mantine/notifications';
import {
  Bell,
  BellOff,
  BellRing,
  KeyRound,
  LogOut,
  MessageSquare,
  MessageSquareOff,
  User,
  Volume2,
  VolumeX,
} from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { UserAvatar } from '@/components/ui/UserAvatar';
import { useLogout } from '@/features/auth/hooks/useAuth';
import {
  getBrowserNotificationPermission,
  isIosDevice,
  isStandalonePwa,
  isWebPushSupported,
  requestAndSubscribeWebPush,
  unsubscribeWebPush,
} from '@/features/notifications/utils/browserNotification';
import { useNotificationSound } from '@/hooks/useNotificationSound';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { UserSummary } from '@/types/auth';

interface AccountMenuProps {
  user: UserSummary;
  isMobile: boolean;
  onOpenChangePassword: () => void;
}

export function AccountMenu({ user, isMobile, onOpenChangePassword }: AccountMenuProps) {
  const navigate = useNavigate();
  const logoutMutation = useLogout();
  const { isMuted, toggleMuted } = useNotificationSound();

  const isMessageToastEnabled = useNotificationStore((state) => state.isMessageToastEnabled);
  const toggleMessageToastEnabled = useNotificationStore(
    (state) => state.toggleMessageToastEnabled,
  );
  const isBrowserNotificationEnabled = useNotificationStore(
    (state) => state.isBrowserNotificationEnabled,
  );
  const setBrowserNotificationEnabled = useNotificationStore(
    (state) => state.setBrowserNotificationEnabled,
  );
  const serverWebPushEnabled = useNotificationStore((state) => state.serverWebPushEnabled);

  const [permission, setPermission] = useState(() => getBrowserNotificationPermission());
  const [isUpdatingPush, setIsUpdatingPush] = useState(false);

  const webPushSupported = isWebPushSupported();
  const isIosBrowserTab = isIosDevice() && !isStandalonePwa();

  const pushLabel = (() => {
    if (isIosBrowserTab) {
      return 'Thông báo đẩy: Cần cài PWA';
    }
    if (!webPushSupported) {
      return 'Thông báo đẩy: Không hỗ trợ';
    }
    if (permission === 'denied') {
      return 'Thông báo đẩy: Bị chặn';
    }
    if (permission === 'default') {
      return 'Thông báo đẩy: Chưa cấp quyền';
    }
    if (serverWebPushEnabled === false) {
      return 'Thông báo đẩy: Server chưa bật';
    }
    return isBrowserNotificationEnabled
      ? 'Thông báo đẩy: Đang bật'
      : 'Thông báo đẩy: Đang tắt';
  })();

  const handleTogglePush = async () => {
    if (isUpdatingPush) {
      return;
    }

    if (isIosBrowserTab) {
      notifications.show({
        title: 'Cài đặt PWA trên iOS',
        message: 'Trên iPhone/iPad, hãy bấm Chia sẻ → Thêm vào Màn hình chính để bật Push.',
        color: 'blue',
      });
      return;
    }

    if (!webPushSupported) {
      notifications.show({
        title: 'Trình duyệt chưa hỗ trợ',
        message: 'Trình duyệt hiện tại không hỗ trợ Web Push.',
        color: 'orange',
      });
      return;
    }

    const currentPerm = getBrowserNotificationPermission();
    setPermission(currentPerm);

    if (currentPerm === 'denied') {
      notifications.show({
        title: 'Quyền thông báo đang bị chặn',
        message: 'Vui lòng mở Cài đặt trang web của trình duyệt để cho phép lại thông báo.',
        color: 'orange',
      });
      return;
    }

    setIsUpdatingPush(true);
    try {
      if (currentPerm === 'granted' && isBrowserNotificationEnabled) {
        setBrowserNotificationEnabled(false);
        await unsubscribeWebPush();
        notifications.show({
          title: 'Đã tắt thông báo đẩy',
          message: 'Thiết bị này sẽ không nhận thông báo đẩy khi đóng tab.',
          color: 'gray',
        });
        return;
      }

      const result = await requestAndSubscribeWebPush(user.id);
      setPermission(getBrowserNotificationPermission());

      if (result === 'granted') {
        setBrowserNotificationEnabled(true);
        notifications.show({
          title: 'Đã bật thông báo đẩy',
          message: 'Thông báo đẩy đã sẵn sàng cho thiết bị này.',
          color: 'green',
        });
      } else if (result === 'server-disabled') {
        setBrowserNotificationEnabled(true);
        notifications.show({
          title: 'Server chưa cấu hình Web Push',
          message: 'Đã bật thông báo khi mở tab, nhưng Push nền cần cấu hình VAPID trên server.',
          color: 'orange',
        });
      } else if (result === 'denied') {
        setBrowserNotificationEnabled(false);
        notifications.show({
          title: 'Đã chặn quyền thông báo',
          message: 'Bạn có thể bật lại trong phần Quyền trang web của trình duyệt.',
          color: 'orange',
        });
      }
    } finally {
      setIsUpdatingPush(false);
    }
  };

  const PushIcon =
    permission === 'denied'
      ? BellOff
      : permission === 'granted' && isBrowserNotificationEnabled
        ? BellRing
        : Bell;

  return (
    <Menu position="bottom-end" width={250}>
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

        <Menu.Item
          leftSection={
            isMessageToastEnabled ? <MessageSquare size={15} /> : <MessageSquareOff size={15} />
          }
          onClick={toggleMessageToastEnabled}
        >
          {isMessageToastEnabled
            ? 'Thông báo tin nhắn nổi: Đang bật'
            : 'Thông báo tin nhắn nổi: Đang tắt'}
        </Menu.Item>

        <Menu.Item
          leftSection={<PushIcon size={15} />}
          disabled={isUpdatingPush}
          onClick={() => void handleTogglePush()}
        >
          {pushLabel}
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
  );
}

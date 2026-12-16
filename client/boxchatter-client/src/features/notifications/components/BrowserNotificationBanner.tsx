import { useState } from 'react';
import { Alert, Box, Button, Group, Text } from '@mantine/core';
import { notifications } from '@mantine/notifications';
import { BellRing, Share, X } from 'lucide-react';
import { useLocation } from 'react-router-dom';
import {
  getBrowserNotificationPermission,
  isIosDevice,
  isStandalonePwa,
  isWebPushSupported,
  requestAndSubscribeWebPush,
} from '@/features/notifications/utils/browserNotification';
import { useAuthStore } from '@/stores/useAuthStore';
import { useNotificationStore } from '@/stores/useNotificationStore';

export function BrowserNotificationBanner() {
  const location = useLocation();
  const userId = useAuthStore((state) => state.user?.id);
  const isBrowserPromptDismissed = useNotificationStore((state) => state.isBrowserPromptDismissed);
  const isIosInstallHintDismissed = useNotificationStore(
    (state) => state.isIosInstallHintDismissed,
  );
  const setBrowserPromptDismissed = useNotificationStore(
    (state) => state.setBrowserPromptDismissed,
  );
  const setIosInstallHintDismissed = useNotificationStore(
    (state) => state.setIosInstallHintDismissed,
  );
  const setBrowserNotificationEnabled = useNotificationStore(
    (state) => state.setBrowserNotificationEnabled,
  );

  const [permission, setPermission] = useState(() => getBrowserNotificationPermission());
  const [isSubscribing, setIsSubscribing] = useState(false);

  // Do not alter height on /messages where .messengerShell uses calc(100dvh - 60px)
  if (location.pathname.startsWith('/messages')) {
    return null;
  }

  const isIos = isIosDevice();
  const isStandalone = isStandalonePwa();

  if (isIos && !isStandalone) {
    if (isIosInstallHintDismissed) {
      return null;
    }

    return (
      <Box mb="sm">
        <Alert
          variant="light"
          color="blue"
          radius="md"
          icon={<Share size={18} />}
          withCloseButton
          closeButtonLabel="Đóng hướng dẫn"
          onClose={() => setIosInstallHintDismissed(true)}
          title="Nhận thông báo khi khóa màn hình trên iPhone / iPad"
        >
          <Group justify="space-between" align="center" gap="xs" wrap="wrap">
            <Text size="xs">
              Bấm nút <strong>Chia sẻ</strong> rồi chọn <strong>Thêm vào Màn hình chính</strong>, sau đó mở ứng dụng từ biểu tượng vừa tạo để bật thông báo đẩy.
            </Text>
            <Button
              size="xs"
              variant="subtle"
              onClick={() => setIosInstallHintDismissed(true)}
            >
              Đã hiểu
            </Button>
          </Group>
        </Alert>
      </Box>
    );
  }

  if (!isWebPushSupported() || permission !== 'default' || isBrowserPromptDismissed) {
    return null;
  }

  const handleEnable = async () => {
    setIsSubscribing(true);
    try {
      const result = await requestAndSubscribeWebPush(userId);
      setPermission(getBrowserNotificationPermission());

      if (result === 'granted') {
        setBrowserNotificationEnabled(true);
        setBrowserPromptDismissed(true);
        notifications.show({
          title: 'Đã bật thông báo đẩy',
          message: 'Bạn sẽ nhận thông báo tin nhắn mới ngay cả khi đóng tab.',
          color: 'green',
        });
      } else if (result === 'server-disabled') {
        setBrowserNotificationEnabled(true);
        setBrowserPromptDismissed(true);
        notifications.show({
          title: 'Đã cấp quyền thông báo trình duyệt',
          message: 'Server chưa bật VAPID Web Push nên thông báo nền khi đóng tab chưa khả dụng.',
          color: 'blue',
        });
      } else if (result === 'denied') {
        setBrowserPromptDismissed(true);
      }
    } finally {
      setIsSubscribing(false);
    }
  };

  return (
    <Box mb="sm">
      <Alert
        variant="light"
        color="blue"
        radius="md"
        icon={<BellRing size={18} />}
        title="Bật thông báo tin nhắn mới"
      >
        <Group justify="space-between" align="center" gap="xs" wrap="wrap">
          <Text size="xs">
            Không bỏ lỡ tin nhắn mới khi bạn đang chuyển sang tab khác hoặc ẩn ứng dụng.
          </Text>
          <Group gap="xs" wrap="nowrap">
            <Button size="xs" loading={isSubscribing} onClick={() => void handleEnable()}>
              Bật thông báo
            </Button>
            <Button
              size="xs"
              variant="subtle"
              color="gray"
              leftSection={<X size={14} />}
              onClick={() => setBrowserPromptDismissed(true)}
            >
              Để sau
            </Button>
          </Group>
        </Group>
      </Alert>
    </Box>
  );
}

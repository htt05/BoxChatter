import { useCallback, useEffect, useState, type ReactNode } from 'react';
import { Button, Center, Loader, Stack, Text } from '@mantine/core';
import { notifications } from '@mantine/notifications';
import axios from 'axios';
import { authApi } from '@/api/authApi';
import { hasSessionHint, useAuthStore } from '@/stores/useAuthStore';
import type { AuthResponse } from '@/types/auth';

const BOOT_REFRESH_TIMEOUT_MS = 45_000;
const SLOW_SERVER_HINT_MS = 3_000;

interface AppInitializerProps {
  children: ReactNode;
}

let initRefreshPromise: Promise<AuthResponse> | null = null;

export function AppInitializer({ children }: AppInitializerProps) {
  const isInitialized = useAuthStore((state) => state.isInitialized);
  const setAuth = useAuthStore((state) => state.setAuth);
  const clearAuth = useAuthStore((state) => state.clearAuth);
  const setInitialized = useAuthStore((state) => state.setInitialized);

  const [isSlowWake, setIsSlowWake] = useState(false);
  const [restoreError, setRestoreError] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);

  const handleRetry = useCallback(() => {
    setRestoreError(null);
    setIsSlowWake(false);
    setRetryCount((count) => count + 1);
  }, []);

  useEffect(() => {
    if (isInitialized) {
      return;
    }

    if (!hasSessionHint()) {
      setInitialized(true);
      return;
    }

    let isMounted = true;
    const slowTimer = window.setTimeout(() => {
      if (isMounted) {
        setIsSlowWake(true);
      }
    }, SLOW_SERVER_HINT_MS);

    const restoreSession = async () => {
      try {
        if (!initRefreshPromise) {
          initRefreshPromise = authApi
            .refreshToken(undefined, BOOT_REFRESH_TIMEOUT_MS)
            .finally(() => {
              initRefreshPromise = null;
            });
        }

        const data = await initRefreshPromise;
        if (isMounted) {
          setRestoreError(null);
          setAuth(data.accessToken, data.user, data.refreshToken);
        }
      } catch (error) {
        if (!isMounted) {
          return;
        }

        if (axios.isAxiosError(error)) {
          const status = error.response?.status;
          if (status === 401 || status === 403) {
            clearAuth();
            setInitialized(true);
            return;
          }

          if (status === 429) {
            notifications.show({
              title: 'Quá nhiều yêu cầu',
              message: 'Bạn thao tác tải lại trang quá nhanh. Vui lòng thử lại sau ít phút.',
              color: 'orange',
            });
            setInitialized(true);
            return;
          }
        }

        // Keep session hint intact on cold-start timeout / network / 5xx so user can retry instead of being logged out.
        setRestoreError('Máy chủ đang khởi động hoặc mạng chưa ổn định. Vui lòng thử lại.');
      } finally {
        window.clearTimeout(slowTimer);
      }
    };

    void restoreSession();

    return () => {
      isMounted = false;
      window.clearTimeout(slowTimer);
    };
  }, [isInitialized, retryCount, setAuth, clearAuth, setInitialized]);

  if (!isInitialized) {
    return (
      <Center mih="100vh" bg="var(--mantine-color-body)" px="md">
        <Stack align="center" gap="sm" ta="center">
          {restoreError ? (
            <>
              <Text size="sm" fw={500}>
                {restoreError}
              </Text>
              <Button size="sm" onClick={handleRetry}>
                Thử lại
              </Button>
            </>
          ) : (
            <>
              <Loader size="md" />
              <Text size="sm" c="dimmed">
                {isSlowWake
                  ? 'Đang đánh thức máy chủ, vui lòng chờ giây lát...'
                  : 'Đang khôi phục phiên đăng nhập...'}
              </Text>
            </>
          )}
        </Stack>
      </Center>
    );
  }

  return <>{children}</>;
}

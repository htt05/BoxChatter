import { useEffect, type ReactNode } from 'react';
import { Center, Loader, Stack, Text } from '@mantine/core';
import { notifications } from '@mantine/notifications';
import axios from 'axios';
import { authApi } from '@/api/authApi';
import { useAuthStore } from '@/stores/useAuthStore';
import type { AuthResponse } from '@/types/auth';

interface AppInitializerProps {
  children: ReactNode;
}

let initRefreshPromise: Promise<AuthResponse> | null = null;

export function AppInitializer({ children }: AppInitializerProps) {
  const isInitialized = useAuthStore((state) => state.isInitialized);
  const setAuth = useAuthStore((state) => state.setAuth);
  const setInitialized = useAuthStore((state) => state.setInitialized);

  useEffect(() => {
    if (isInitialized) {
      return;
    }

    let isMounted = true;

    const restoreSession = async () => {
      try {
        if (!initRefreshPromise) {
          initRefreshPromise = authApi.refreshToken().finally(() => {
            initRefreshPromise = null;
          });
        }

        const data = await initRefreshPromise;
        if (isMounted) {
          setAuth(data.accessToken, data.user);
        }
      } catch (error) {
        if (isMounted) {
          if (axios.isAxiosError(error) && error.response?.status === 429) {
            notifications.show({
              title: 'Quá nhiều yêu cầu',
              message: 'Bạn thao tác tải lại trang quá nhanh. Vui lòng thử lại sau ít phút.',
              color: 'orange',
            });
          }
          setInitialized(true);
        }
      }
    };

    void restoreSession();

    return () => {
      isMounted = false;
    };
  }, [isInitialized, setAuth, setInitialized]);

  if (!isInitialized) {
    return (
      <Center mih="100vh" bg="var(--mantine-color-body)">
        <Stack align="center" gap="sm">
          <Loader size="md" />
          <Text size="sm" c="dimmed">
            Restoring session...
          </Text>
        </Stack>
      </Center>
    );
  }

  return <>{children}</>;
}

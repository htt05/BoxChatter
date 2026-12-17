import { useMutation, useQueryClient } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import { useLocation, useNavigate } from 'react-router-dom';
import { authApi } from '@/api/authApi';
import { unsubscribeWebPush } from '@/features/notifications/utils/browserNotification';
import { stopSignalR } from '@/hooks/useSignalR';
import { useAuthStore } from '@/stores/useAuthStore';
import { useChatStore } from '@/stores/useChatStore';
import { useFeedStore } from '@/stores/useFeedStore';
import { useNotificationStore } from '@/stores/useNotificationStore';
import type { ChangePasswordRequest, LoginRequest, RegisterRequest } from '@/types/auth';
import { extractApiErrorMessage } from '@/utils/errorMessage';

export const extractAuthErrorMessage = extractApiErrorMessage;

export function useLogin() {
  const setAuth = useAuthStore((state) => state.setAuth);
  const navigate = useNavigate();
  const location = useLocation();

  return useMutation({
    mutationFn: (payload: LoginRequest) => authApi.login(payload),
    onSuccess: (data) => {
      setAuth(data.accessToken, data.user, data.refreshToken);
      const from = (location.state as { from?: { pathname?: string; search?: string } } | null)?.from;
      const targetUrl = from?.pathname ? `${from.pathname}${from.search ?? ''}` : '/';
      navigate(targetUrl, { replace: true });
    },
  });
}

export function useRegister() {
  const setAuth = useAuthStore((state) => state.setAuth);
  const navigate = useNavigate();

  return useMutation({
    mutationFn: (payload: RegisterRequest) => authApi.register(payload),
    onSuccess: (data) => {
      setAuth(data.accessToken, data.user, data.refreshToken);
      notifications.show({
        title: 'Chào mừng đến với BoxChatter',
        message: 'Tài khoản của bạn đã được tạo thành công.',
        color: 'green',
      });
      navigate('/', { replace: true });
    },
  });
}

export function useLogout() {
  const clearAuth = useAuthStore((state) => state.clearAuth);
  const queryClient = useQueryClient();
  const navigate = useNavigate();

  return useMutation({
    mutationFn: async () => {
      try {
        await unsubscribeWebPush();
      } catch {
        // Never block logout on push unsubscribe failures
      }

      try {
        await authApi.logout();
      } finally {
        await stopSignalR();
      }
    },
    onSettled: () => {
      useChatStore.getState().resetChatState();
      useFeedStore.getState().setSavedScrollY(0);
      useNotificationStore.getState().resetNotificationSessionState();
      if (typeof document !== 'undefined') {
        document.title = 'BOXCHATTER';
      }
      queryClient.clear();
      clearAuth();
      navigate('/login', { replace: true });
    },
  });
}

export function useChangePassword(onSuccessCallback?: () => void) {
  const clearAuth = useAuthStore((state) => state.clearAuth);
  const navigate = useNavigate();

  return useMutation({
    mutationFn: (payload: ChangePasswordRequest) => authApi.changePassword(payload),
    onSuccess: async () => {
      await unsubscribeWebPush();
      await stopSignalR();
      useChatStore.getState().resetChatState();
      useFeedStore.getState().setSavedScrollY(0);
      useNotificationStore.getState().resetNotificationSessionState();
      if (typeof document !== 'undefined') {
        document.title = 'BOXCHATTER';
      }
      notifications.show({
        title: 'Đã cập nhật mật khẩu',
        message: 'Mật khẩu của bạn đã được thay đổi. Vui lòng đăng nhập lại.',
        color: 'green',
      });
      onSuccessCallback?.();
      clearAuth();
      navigate('/login', { replace: true });
    },
  });
}

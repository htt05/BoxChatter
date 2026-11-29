import { useMutation } from '@tanstack/react-query';
import { notifications } from '@mantine/notifications';
import type { AxiosError } from 'axios';
import { useLocation, useNavigate } from 'react-router-dom';
import { authApi } from '@/api/authApi';
import { useAuthStore } from '@/stores/useAuthStore';
import type { ChangePasswordRequest, LoginRequest, RegisterRequest } from '@/types/auth';

interface ProblemDetailsPayload {
  detail?: string;
  title?: string;
  errors?: Record<string, string[]>;
}

export function extractAuthErrorMessage(error: unknown, fallback: string): string {
  const axiosError = error as AxiosError<ProblemDetailsPayload> | undefined;
  const status = axiosError?.response?.status;
  const data = axiosError?.response?.data;

  if (status === 429) {
    return data?.detail ?? 'Too many attempts. Please wait a minute and try again.';
  }

  if (data?.errors) {
    const firstFieldErrors = Object.values(data.errors)[0];
    if (firstFieldErrors && firstFieldErrors.length > 0) {
      return firstFieldErrors[0];
    }
  }

  if (data?.detail) {
    return data.detail;
  }

  if (data?.title) {
    return data.title;
  }

  return fallback;
}

export function useLogin() {
  const setAuth = useAuthStore((state) => state.setAuth);
  const navigate = useNavigate();
  const location = useLocation();

  return useMutation({
    mutationFn: (payload: LoginRequest) => authApi.login(payload),
    onSuccess: (data) => {
      setAuth(data.accessToken, data.user);
      const from = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname;
      navigate(from || '/', { replace: true });
    },
  });
}

export function useRegister() {
  const setAuth = useAuthStore((state) => state.setAuth);
  const navigate = useNavigate();

  return useMutation({
    mutationFn: (payload: RegisterRequest) => authApi.register(payload),
    onSuccess: (data) => {
      setAuth(data.accessToken, data.user);
      notifications.show({
        title: 'Welcome to BoxChatter',
        message: 'Your account has been created.',
        color: 'green',
      });
      navigate('/', { replace: true });
    },
  });
}

export function useLogout() {
  const clearAuth = useAuthStore((state) => state.clearAuth);
  const navigate = useNavigate();

  return useMutation({
    mutationFn: () => authApi.logout(),
    onSettled: () => {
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
    onSuccess: () => {
      notifications.show({
        title: 'Password updated',
        message: 'Your password was changed. Please sign in again.',
        color: 'green',
      });
      onSuccessCallback?.();
      clearAuth();
      navigate('/login', { replace: true });
    },
  });
}

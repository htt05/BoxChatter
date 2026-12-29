import { axiosClient } from '@/api/axiosClient';
import { getStoredRefreshToken } from '@/stores/useAuthStore';
import type {
  AuthResponse,
  ChangePasswordRequest,
  LoginRequest,
  RegisterRequest,
  UserSummary,
} from '@/types/auth';

export const authApi = {
  login: async (payload: LoginRequest): Promise<AuthResponse> => {
    const { data } = await axiosClient.post<AuthResponse>('/api/auth/login', payload);
    return data;
  },

  register: async (payload: RegisterRequest): Promise<AuthResponse> => {
    const { data } = await axiosClient.post<AuthResponse>('/api/auth/register', payload);
    return data;
  },

  refreshToken: async (refreshToken?: string | null, timeoutMs?: number): Promise<AuthResponse> => {
    const token = refreshToken ?? getStoredRefreshToken();
    const { data } = await axiosClient.post<AuthResponse>(
      '/api/auth/refresh-token',
      { refreshToken: token },
      timeoutMs ? { timeout: timeoutMs } : undefined,
    );
    return data;
  },

  logout: async (refreshToken?: string | null): Promise<void> => {
    const token = refreshToken ?? getStoredRefreshToken();
    await axiosClient.post('/api/auth/logout', {
      refreshToken: token,
    });
  },

  getMe: async (): Promise<UserSummary> => {
    const { data } = await axiosClient.get<UserSummary>('/api/auth/me');
    return data;
  },

  changePassword: async (payload: ChangePasswordRequest): Promise<void> => {
    await axiosClient.put('/api/auth/change-password', payload);
  },
};

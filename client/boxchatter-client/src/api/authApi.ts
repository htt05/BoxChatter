import { axiosClient } from '@/api/axiosClient';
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

  refreshToken: async (): Promise<AuthResponse> => {
    const { data } = await axiosClient.post<AuthResponse>('/api/auth/refresh-token');
    return data;
  },

  logout: async (): Promise<void> => {
    await axiosClient.post('/api/auth/logout');
  },

  getMe: async (): Promise<UserSummary> => {
    const { data } = await axiosClient.get<UserSummary>('/api/auth/me');
    return data;
  },

  changePassword: async (payload: ChangePasswordRequest): Promise<void> => {
    await axiosClient.put('/api/auth/change-password', payload);
  },
};

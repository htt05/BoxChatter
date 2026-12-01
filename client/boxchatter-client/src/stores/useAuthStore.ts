import { create } from 'zustand';
import type { UserSummary } from '@/types/auth';

interface AuthState {
  accessToken: string | null;
  user: UserSummary | null;
  isInitialized: boolean;
  setAuth: (accessToken: string, user: UserSummary) => void;
  updateUser: (partialUser: Partial<UserSummary>) => void;
  clearAuth: () => void;
  setInitialized: (isInitialized: boolean) => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  user: null,
  isInitialized: false,
  setAuth: (accessToken, user) =>
    set({
      accessToken,
      user,
      isInitialized: true,
    }),
  updateUser: (partialUser) =>
    set((state) => ({
      user: state.user ? { ...state.user, ...partialUser } : null,
    })),
  clearAuth: () =>
    set({
      accessToken: null,
      user: null,
    }),
  setInitialized: (isInitialized) =>
    set({
      isInitialized,
    }),
}));

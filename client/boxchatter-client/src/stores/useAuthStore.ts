import { create } from 'zustand';
import { broadcastAuthEvent, subscribeAuthEvents } from '@/stores/authBroadcast';
import type { UserSummary } from '@/types/auth';

interface AuthState {
  accessToken: string | null;
  user: UserSummary | null;
  isInitialized: boolean;
  setAuth: (accessToken: string, user: UserSummary, broadcast?: boolean) => void;
  updateUser: (partialUser: Partial<UserSummary>) => void;
  clearAuth: (broadcast?: boolean) => void;
  setInitialized: (isInitialized: boolean) => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  user: null,
  isInitialized: false,
  setAuth: (accessToken, user, broadcast = true) => {
    set({
      accessToken,
      user,
      isInitialized: true,
    });
    if (broadcast) {
      broadcastAuthEvent({ type: 'SET_AUTH', accessToken, user });
    }
  },
  updateUser: (partialUser) =>
    set((state) => ({
      user: state.user ? { ...state.user, ...partialUser } : null,
    })),
  clearAuth: (broadcast = true) => {
    set({
      accessToken: null,
      user: null,
    });
    if (broadcast) {
      broadcastAuthEvent({ type: 'CLEAR_AUTH' });
    }
  },
  setInitialized: (isInitialized) =>
    set({
      isInitialized,
    }),
}));

subscribeAuthEvents((message) => {
  const { setAuth, clearAuth } = useAuthStore.getState();
  if (message.type === 'SET_AUTH') {
    setAuth(message.accessToken, message.user, false);
  } else if (message.type === 'CLEAR_AUTH') {
    clearAuth(false);
  }
});

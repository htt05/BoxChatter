import { create } from 'zustand';
import { broadcastAuthEvent, subscribeAuthEvents } from '@/stores/authBroadcast';
import type { UserSummary } from '@/types/auth';

const SESSION_HINT_KEY = 'boxchatter_has_session';

export function hasSessionHint(): boolean {
  if (typeof window === 'undefined') {
    return false;
  }

  try {
    return window.localStorage.getItem(SESSION_HINT_KEY) === '1';
  } catch {
    return false;
  }
}

function setSessionHint(hasSession: boolean): void {
  if (typeof window === 'undefined') {
    return;
  }

  try {
    if (hasSession) {
      window.localStorage.setItem(SESSION_HINT_KEY, '1');
    } else {
      window.localStorage.removeItem(SESSION_HINT_KEY);
    }
  } catch {
    // Ignore storage errors (e.g., private browsing restrictions)
  }
}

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
  isInitialized: !hasSessionHint(),
  setAuth: (accessToken, user, broadcast = true) => {
    setSessionHint(true);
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
    setSessionHint(false);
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

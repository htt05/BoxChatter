import { create } from 'zustand';
import { broadcastAuthEvent, subscribeAuthEvents } from '@/stores/authBroadcast';
import type { UserSummary } from '@/types/auth';

const SESSION_HINT_KEY = 'boxchatter_has_session';
const REFRESH_TOKEN_KEY = 'boxchatter_refresh_token';

export function getStoredRefreshToken(): string | null {
  if (typeof window === 'undefined') {
    return null;
  }

  try {
    return window.localStorage.getItem(REFRESH_TOKEN_KEY);
  } catch {
    return null;
  }
}

function setStoredRefreshToken(refreshToken: string | null): void {
  if (typeof window === 'undefined') {
    return;
  }

  try {
    if (refreshToken) {
      window.localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken);
    } else {
      window.localStorage.removeItem(REFRESH_TOKEN_KEY);
    }
  } catch {
    // Ignore storage errors (e.g., private browsing restrictions)
  }
}

export function hasSessionHint(): boolean {
  if (typeof window === 'undefined') {
    return false;
  }

  try {
    return (
      Boolean(window.localStorage.getItem(REFRESH_TOKEN_KEY)) ||
      window.localStorage.getItem(SESSION_HINT_KEY) === '1'
    );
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
  setAuth: (
    accessToken: string,
    user: UserSummary,
    refreshToken?: string | null,
    broadcast?: boolean,
  ) => void;
  updateUser: (partialUser: Partial<UserSummary>) => void;
  clearAuth: (broadcast?: boolean) => void;
  setInitialized: (isInitialized: boolean) => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  accessToken: null,
  user: null,
  isInitialized: !hasSessionHint(),
  setAuth: (accessToken, user, refreshToken, broadcast = true) => {
    setSessionHint(true);
    if (refreshToken) {
      setStoredRefreshToken(refreshToken);
    }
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
    setStoredRefreshToken(null);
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
    setAuth(message.accessToken, message.user, undefined, false);
  } else if (message.type === 'CLEAR_AUTH') {
    clearAuth(false);
  }
});

import { create } from 'zustand';
import type { AiStreamingState } from '@/types/chat';

const MAX_OPEN_POPUP_WINDOWS = 3;
const CHAT_THEMES_STORAGE_KEY = 'boxchatter_chat_themes';

export const CHAT_THEME_COLORS = [
  { name: 'Xanh dương', hex: '#228be6' },
  { name: 'Tím nho', hex: '#be4bdb' },
  { name: 'Xanh ngọc', hex: '#12b886' },
  { name: 'Cam', hex: '#fd7e14' },
  { name: 'Hồng', hex: '#e64980' },
] as const;

export const DEFAULT_CHAT_THEME = CHAT_THEME_COLORS[0].hex;

function loadStoredThemes(): Record<string, string> {
  if (typeof window === 'undefined') {
    return {};
  }

  try {
    const raw = window.localStorage.getItem(CHAT_THEMES_STORAGE_KEY);
    if (!raw) {
      return {};
    }
    const parsed = JSON.parse(raw) as unknown;
    return parsed && typeof parsed === 'object' ? (parsed as Record<string, string>) : {};
  } catch {
    return {};
  }
}

function saveStoredThemes(themes: Record<string, string>): void {
  if (typeof window === 'undefined') {
    return;
  }

  try {
    window.localStorage.setItem(CHAT_THEMES_STORAGE_KEY, JSON.stringify(themes));
  } catch {
    // Ignore storage quota errors
  }
}

interface ChatState {
  activeConversationId: string | null;
  openWindows: string[];
  minimizedWindows: string[];
  typingUsers: Record<string, string[]>;
  onlineUserIds: Set<string>;
  lastSeenByUserId: Record<string, string>;
  themeColors: Record<string, string>;
  isSignalRConnected: boolean;
  isMobileThreadOpen: boolean;
  aiStreams: Record<string, AiStreamingState>;

  setActiveConversation: (conversationId: string | null) => void;
  setMobileThreadOpen: (open: boolean) => void;
  openWindow: (conversationId: string) => void;
  closeWindow: (conversationId: string) => void;
  minimizeWindow: (conversationId: string) => void;
  restoreWindow: (conversationId: string) => void;
  setTyping: (conversationId: string, userId: string, isTyping: boolean) => void;
  setUserOnline: (userId: string) => void;
  setUserOffline: (userId: string, lastSeen?: string | null) => void;
  syncOnlineUsers: (onlineIds: string[], knownIds?: string[]) => void;
  setThemeColor: (conversationId: string, hexColor: string) => void;
  setSignalRConnected: (connected: boolean) => void;
  startAiStream: (conversationId: string, tempMessageId: string, botUserId: string) => void;
  appendAiChunk: (conversationId: string, tempMessageId: string, chunk: string) => void;
  endAiStream: (conversationId: string, tempMessageId: string) => void;
  failAiStream: (conversationId: string, tempMessageId: string, errorMessage: string) => void;
  clearAiStreamError: (conversationId: string) => void;
  resetChatState: () => void;
}

export const useChatStore = create<ChatState>((set) => ({
  activeConversationId: null,
  openWindows: [],
  minimizedWindows: [],
  typingUsers: {},
  onlineUserIds: new Set<string>(),
  lastSeenByUserId: {},
  themeColors: loadStoredThemes(),
  isSignalRConnected: false,
  isMobileThreadOpen: false,
  aiStreams: {},

  setActiveConversation: (conversationId) =>
    set({
      activeConversationId: conversationId,
    }),

  setMobileThreadOpen: (open) =>
    set({
      isMobileThreadOpen: open,
    }),

  openWindow: (conversationId) =>
    set((state) => {
      const nextMinimized = state.minimizedWindows.filter((id) => id !== conversationId);
      if (state.openWindows.includes(conversationId)) {
        return {
          minimizedWindows: nextMinimized,
        };
      }

      const nextOpen = [...state.openWindows, conversationId];
      if (nextOpen.length > MAX_OPEN_POPUP_WINDOWS) {
        const evicted = nextOpen.shift();
        if (evicted && !nextMinimized.includes(evicted)) {
          nextMinimized.push(evicted);
        }
      }

      return {
        openWindows: nextOpen,
        minimizedWindows: nextMinimized,
      };
    }),

  closeWindow: (conversationId) =>
    set((state) => ({
      openWindows: state.openWindows.filter((id) => id !== conversationId),
      minimizedWindows: state.minimizedWindows.filter((id) => id !== conversationId),
    })),

  minimizeWindow: (conversationId) =>
    set((state) => {
      const nextOpen = state.openWindows.filter((id) => id !== conversationId);
      const nextMinimized = state.minimizedWindows.includes(conversationId)
        ? state.minimizedWindows
        : [...state.minimizedWindows, conversationId];
      return {
        openWindows: nextOpen,
        minimizedWindows: nextMinimized,
      };
    }),

  restoreWindow: (conversationId) =>
    set((state) => {
      const nextMinimized = state.minimizedWindows.filter((id) => id !== conversationId);
      const nextOpen = state.openWindows.includes(conversationId)
        ? state.openWindows
        : [...state.openWindows, conversationId];

      if (nextOpen.length > MAX_OPEN_POPUP_WINDOWS) {
        const evicted = nextOpen.shift();
        if (evicted && !nextMinimized.includes(evicted)) {
          nextMinimized.push(evicted);
        }
      }

      return {
        openWindows: nextOpen,
        minimizedWindows: nextMinimized,
      };
    }),

  setTyping: (conversationId, userId, isTyping) =>
    set((state) => {
      const current = state.typingUsers[conversationId] ?? [];
      const exists = current.includes(userId);

      if (isTyping && exists) {
        return state;
      }
      if (!isTyping && !exists) {
        return state;
      }

      const nextList = isTyping
        ? [...current, userId]
        : current.filter((id) => id !== userId);

      return {
        typingUsers: {
          ...state.typingUsers,
          [conversationId]: nextList,
        },
      };
    }),

  setUserOnline: (userId) =>
    set((state) => {
      if (state.onlineUserIds.has(userId)) {
        return state;
      }
      const nextSet = new Set(state.onlineUserIds);
      nextSet.add(userId);
      return {
        onlineUserIds: nextSet,
      };
    }),

  setUserOffline: (userId, lastSeen) =>
    set((state) => {
      const nextSet = new Set(state.onlineUserIds);
      nextSet.delete(userId);
      return {
        onlineUserIds: nextSet,
        lastSeenByUserId: lastSeen
          ? { ...state.lastSeenByUserId, [userId]: lastSeen }
          : state.lastSeenByUserId,
      };
    }),

  syncOnlineUsers: (onlineIds, knownIds) =>
    set((state) => {
      const onlineLookup = new Set(onlineIds);
      const nextSet = new Set(state.onlineUserIds);
      let changed = false;

      if (knownIds) {
        for (const id of knownIds) {
          if (!onlineLookup.has(id) && nextSet.has(id)) {
            nextSet.delete(id);
            changed = true;
          }
        }
      }

      for (const id of onlineIds) {
        if (!nextSet.has(id)) {
          nextSet.add(id);
          changed = true;
        }
      }

      return changed ? { onlineUserIds: nextSet } : state;
    }),

  setThemeColor: (conversationId, hexColor) =>
    set((state) => {
      const nextThemes = {
        ...state.themeColors,
        [conversationId]: hexColor,
      };
      saveStoredThemes(nextThemes);
      return {
        themeColors: nextThemes,
      };
    }),

  setSignalRConnected: (connected) =>
    set({
      isSignalRConnected: connected,
    }),

  startAiStream: (conversationId, tempMessageId, botUserId) =>
    set((state) => ({
      aiStreams: {
        ...state.aiStreams,
        [conversationId]: {
          tempMessageId,
          botUserId,
          content: '',
          isStreaming: true,
          error: null,
        },
      },
    })),

  appendAiChunk: (conversationId, tempMessageId, chunk) =>
    set((state) => {
      const existing = state.aiStreams[conversationId];
      if (!existing || existing.tempMessageId !== tempMessageId) {
        return state;
      }

      return {
        aiStreams: {
          ...state.aiStreams,
          [conversationId]: {
            ...existing,
            content: existing.content + chunk,
          },
        },
      };
    }),

  endAiStream: (conversationId, tempMessageId) =>
    set((state) => {
      const existing = state.aiStreams[conversationId];
      if (!existing || existing.tempMessageId !== tempMessageId) {
        return state;
      }

      const nextStreams = { ...state.aiStreams };
      delete nextStreams[conversationId];
      return { aiStreams: nextStreams };
    }),

  failAiStream: (conversationId, tempMessageId, errorMessage) =>
    set((state) => {
      const existing = state.aiStreams[conversationId];
      if (existing && existing.tempMessageId !== tempMessageId) {
        return state;
      }

      return {
        aiStreams: {
          ...state.aiStreams,
          [conversationId]: {
            tempMessageId,
            botUserId: existing?.botUserId ?? '',
            content: '',
            isStreaming: false,
            error: errorMessage,
          },
        },
      };
    }),

  clearAiStreamError: (conversationId) =>
    set((state) => {
      const nextStreams = { ...state.aiStreams };
      delete nextStreams[conversationId];
      return { aiStreams: nextStreams };
    }),

  resetChatState: () =>
    set({
      activeConversationId: null,
      openWindows: [],
      minimizedWindows: [],
      typingUsers: {},
      onlineUserIds: new Set<string>(),
      lastSeenByUserId: {},
      isSignalRConnected: false,
      isMobileThreadOpen: false,
      aiStreams: {},
    }),
}));

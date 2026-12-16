import { create } from 'zustand';

export const SOUND_MUTED_STORAGE_KEY = 'boxchatter_sound_muted';
export const MESSAGE_TOAST_ENABLED_STORAGE_KEY = 'boxchatter_message_toast_enabled';
export const BROWSER_NOTIFICATION_ENABLED_STORAGE_KEY = 'boxchatter_browser_notification_enabled';
export const BROWSER_PROMPT_DISMISSED_STORAGE_KEY = 'boxchatter_browser_prompt_dismissed';
export const IOS_INSTALL_HINT_DISMISSED_STORAGE_KEY = 'boxchatter_ios_install_hint_dismissed';

function loadStoredBoolean(key: string, defaultValue: boolean): boolean {
  if (typeof window === 'undefined') {
    return defaultValue;
  }

  try {
    const raw = window.localStorage.getItem(key);
    if (raw === null) {
      return defaultValue;
    }
    return raw === 'true';
  } catch {
    return defaultValue;
  }
}

function saveStoredBoolean(key: string, value: boolean): void {
  if (typeof window === 'undefined') {
    return;
  }

  try {
    window.localStorage.setItem(key, String(value));
  } catch {
    // Ignore storage quota or privacy mode errors
  }
}

interface NotificationUiState {
  isSoundMuted: boolean;
  isMessageToastEnabled: boolean;
  isBrowserNotificationEnabled: boolean;
  isBrowserPromptDismissed: boolean;
  isIosInstallHintDismissed: boolean;
  isBellPopoverOpen: boolean;
  knownUnreadIds: Set<string>;
  initialUnreadNoticeUserId: string | null;
  serverWebPushEnabled: boolean | null;

  setSoundMuted: (muted: boolean) => void;
  toggleSoundMuted: () => void;
  setMessageToastEnabled: (enabled: boolean) => void;
  toggleMessageToastEnabled: () => void;
  setBrowserNotificationEnabled: (enabled: boolean) => void;
  setBrowserPromptDismissed: (dismissed: boolean) => void;
  setIosInstallHintDismissed: (dismissed: boolean) => void;
  setBellPopoverOpen: (open: boolean) => void;
  setInitialUnreadNoticeUserId: (userId: string | null) => void;
  setServerWebPushEnabled: (enabled: boolean | null) => void;
  recordKnownUnreadIds: (ids: string[]) => void;
  removeKnownUnreadIds: (ids: string[]) => void;
  clearKnownUnreadIds: () => void;
  resetNotificationSessionState: () => void;
}

export const useNotificationStore = create<NotificationUiState>((set) => ({
  isSoundMuted: loadStoredBoolean(SOUND_MUTED_STORAGE_KEY, false),
  isMessageToastEnabled: loadStoredBoolean(MESSAGE_TOAST_ENABLED_STORAGE_KEY, true),
  isBrowserNotificationEnabled: loadStoredBoolean(BROWSER_NOTIFICATION_ENABLED_STORAGE_KEY, true),
  isBrowserPromptDismissed: loadStoredBoolean(BROWSER_PROMPT_DISMISSED_STORAGE_KEY, false),
  isIosInstallHintDismissed: loadStoredBoolean(IOS_INSTALL_HINT_DISMISSED_STORAGE_KEY, false),
  isBellPopoverOpen: false,
  knownUnreadIds: new Set<string>(),
  initialUnreadNoticeUserId: null,
  serverWebPushEnabled: null,

  setSoundMuted: (muted) => {
    saveStoredBoolean(SOUND_MUTED_STORAGE_KEY, muted);
    set({ isSoundMuted: muted });
  },

  toggleSoundMuted: () =>
    set((state) => {
      const nextMuted = !state.isSoundMuted;
      saveStoredBoolean(SOUND_MUTED_STORAGE_KEY, nextMuted);
      return { isSoundMuted: nextMuted };
    }),

  setMessageToastEnabled: (enabled) => {
    saveStoredBoolean(MESSAGE_TOAST_ENABLED_STORAGE_KEY, enabled);
    set({ isMessageToastEnabled: enabled });
  },

  toggleMessageToastEnabled: () =>
    set((state) => {
      const next = !state.isMessageToastEnabled;
      saveStoredBoolean(MESSAGE_TOAST_ENABLED_STORAGE_KEY, next);
      return { isMessageToastEnabled: next };
    }),

  setBrowserNotificationEnabled: (enabled) => {
    saveStoredBoolean(BROWSER_NOTIFICATION_ENABLED_STORAGE_KEY, enabled);
    set({ isBrowserNotificationEnabled: enabled });
  },

  setBrowserPromptDismissed: (dismissed) => {
    saveStoredBoolean(BROWSER_PROMPT_DISMISSED_STORAGE_KEY, dismissed);
    set({ isBrowserPromptDismissed: dismissed });
  },

  setIosInstallHintDismissed: (dismissed) => {
    saveStoredBoolean(IOS_INSTALL_HINT_DISMISSED_STORAGE_KEY, dismissed);
    set({ isIosInstallHintDismissed: dismissed });
  },

  setBellPopoverOpen: (open) => set({ isBellPopoverOpen: open }),

  setInitialUnreadNoticeUserId: (userId) => set({ initialUnreadNoticeUserId: userId }),

  setServerWebPushEnabled: (enabled) => set({ serverWebPushEnabled: enabled }),

  recordKnownUnreadIds: (ids) =>
    set((state) => {
      if (ids.length === 0) {
        return state;
      }
      let changed = false;
      const next = new Set(state.knownUnreadIds);
      for (const id of ids) {
        if (!next.has(id)) {
          next.add(id);
          changed = true;
        }
      }
      return changed ? { knownUnreadIds: next } : state;
    }),

  removeKnownUnreadIds: (ids) =>
    set((state) => {
      if (ids.length === 0 || state.knownUnreadIds.size === 0) {
        return state;
      }
      let changed = false;
      const next = new Set(state.knownUnreadIds);
      for (const id of ids) {
        if (next.delete(id)) {
          changed = true;
        }
      }
      return changed ? { knownUnreadIds: next } : state;
    }),

  clearKnownUnreadIds: () => set({ knownUnreadIds: new Set<string>() }),

  resetNotificationSessionState: () =>
    set({
      isBellPopoverOpen: false,
      knownUnreadIds: new Set<string>(),
      initialUnreadNoticeUserId: null,
      serverWebPushEnabled: null,
    }),
}));

import { create } from 'zustand';

export const SOUND_MUTED_STORAGE_KEY = 'boxchatter_sound_muted';

function loadStoredSoundMuted(): boolean {
  if (typeof window === 'undefined') {
    return false;
  }

  try {
    return window.localStorage.getItem(SOUND_MUTED_STORAGE_KEY) === 'true';
  } catch {
    return false;
  }
}

function saveStoredSoundMuted(muted: boolean): void {
  if (typeof window === 'undefined') {
    return;
  }

  try {
    window.localStorage.setItem(SOUND_MUTED_STORAGE_KEY, String(muted));
  } catch {
    // Ignore storage quota or privacy mode errors
  }
}

interface NotificationUiState {
  isSoundMuted: boolean;
  isBellPopoverOpen: boolean;
  knownUnreadIds: Set<string>;
  setSoundMuted: (muted: boolean) => void;
  toggleSoundMuted: () => void;
  setBellPopoverOpen: (open: boolean) => void;
  recordKnownUnreadIds: (ids: string[]) => void;
  removeKnownUnreadIds: (ids: string[]) => void;
  clearKnownUnreadIds: () => void;
}

export const useNotificationStore = create<NotificationUiState>((set) => ({
  isSoundMuted: loadStoredSoundMuted(),
  isBellPopoverOpen: false,
  knownUnreadIds: new Set<string>(),

  setSoundMuted: (muted) => {
    saveStoredSoundMuted(muted);
    set({ isSoundMuted: muted });
  },

  toggleSoundMuted: () =>
    set((state) => {
      const nextMuted = !state.isSoundMuted;
      saveStoredSoundMuted(nextMuted);
      return { isSoundMuted: nextMuted };
    }),

  setBellPopoverOpen: (open) => set({ isBellPopoverOpen: open }),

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
}));

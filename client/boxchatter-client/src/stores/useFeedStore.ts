import { create } from 'zustand';

interface FeedUiState {
  savedScrollY: number;
  pendingRefresh: boolean;
  setSavedScrollY: (scrollY: number) => void;
  requestFeedRefresh: () => void;
  consumePendingRefresh: () => boolean;
}

export const useFeedStore = create<FeedUiState>((set, get) => ({
  savedScrollY: 0,
  pendingRefresh: false,
  setSavedScrollY: (scrollY) =>
    set({
      savedScrollY: Math.max(0, scrollY),
    }),
  requestFeedRefresh: () =>
    set({
      savedScrollY: 0,
      pendingRefresh: true,
    }),
  consumePendingRefresh: () => {
    if (!get().pendingRefresh) {
      return false;
    }
    set({ pendingRefresh: false });
    return true;
  },
}));

import { beforeEach, describe, expect, it } from 'vitest';
import { useFeedStore } from '@/stores/useFeedStore';

describe('useFeedStore', () => {
  beforeEach(() => {
    useFeedStore.setState({ savedScrollY: 0, pendingRefresh: false });
  });

  it('persists non-negative feed scroll positions', () => {
    useFeedStore.getState().setSavedScrollY(1240);
    expect(useFeedStore.getState().savedScrollY).toBe(1240);

    useFeedStore.getState().setSavedScrollY(-50);
    expect(useFeedStore.getState().savedScrollY).toBe(0);
  });

  it('resets scroll and marks pending refresh once when requested', () => {
    useFeedStore.getState().setSavedScrollY(900);
    useFeedStore.getState().requestFeedRefresh();

    expect(useFeedStore.getState().savedScrollY).toBe(0);
    expect(useFeedStore.getState().pendingRefresh).toBe(true);

    expect(useFeedStore.getState().consumePendingRefresh()).toBe(true);
    expect(useFeedStore.getState().pendingRefresh).toBe(false);
    expect(useFeedStore.getState().consumePendingRefresh()).toBe(false);
  });
});
